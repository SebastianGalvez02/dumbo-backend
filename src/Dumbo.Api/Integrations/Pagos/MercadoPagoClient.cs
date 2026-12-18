
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dumbo.Api.DTOs.Pedidos;
using Microsoft.Extensions.Options;

namespace Dumbo.Api.Integrations.Pagos;

public sealed class MercadoPagoClient(HttpClient http, IOptions<MercadoPagoOptions> options)
{
    public bool CheckoutConfigurado => !string.IsNullOrWhiteSpace(options.Value.AccessTokenPrueba);

    public bool WebhookConfigurado => CheckoutConfigurado && !string.IsNullOrWhiteSpace(options.Value.FirmaWebhook);

    internal static string CrearSolicitud(string referencia, string correo, PedidoDto pedido, string urlRetorno) =>
        JsonSerializer.Serialize(new
        {
            type = "online",
            processing_mode = "manual",
            external_reference = referencia,
            total_amount = FormatearPesos(pedido.Total),
            payer = new { email = correo },
            config = new
            {
                online = new
                {
                    retries = new { allowed = false },
                    // Al terminar, Mercado Pago devuelve al comprador a Dumbo.
                    success_url = urlRetorno,
                    pending_url = urlRetorno,
                    failure_url = urlRetorno,
                    auto_return = "all"
                }
            },
            items = pedido.Detalles.Select(item => new
            {
                title = string.Concat(item.Nombre.EnumerateRunes().Take(256)),
                quantity = item.Cantidad,
                unit_price = FormatearPesos(item.PrecioUnitario)
            })
        });

    private static string FormatearPesos(decimal importe) => importe.ToString("0", CultureInfo.InvariantCulture);

    internal async Task<OrdenMercadoPago> CrearAsync(string referencia, string solicitud, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/orders");
        request.Headers.Add("X-Idempotency-Key", referencia);
        request.Content = new StringContent(solicitud, Encoding.UTF8, "application/json");
        return (await EnviarAsync(request, ct))!;
    }

    internal async Task<OrdenMercadoPago?> ObtenerAsync(string ordenId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"v1/orders/{Uri.EscapeDataString(ordenId)}");
        return await EnviarAsync(request, ct);
    }


    internal async Task<OrdenMercadoPago> CancelarAsync(string ordenId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"v1/orders/{Uri.EscapeDataString(ordenId)}/cancel");
        request.Headers.Add("X-Idempotency-Key", Guid.NewGuid().ToString("D"));
        return (await EnviarAsync(request, ct))!;
    }

    internal static bool EsOrdenDePrueba(string? id) =>
        id is { Length: 32 } && id.StartsWith("ORDTST", StringComparison.OrdinalIgnoreCase) &&
        id.All(char.IsAsciiLetterOrDigit);

    internal static bool EsCheckoutChile(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
        uri.Host == "www.mercadopago.cl" && uri.AbsolutePath.StartsWith("/checkout/", StringComparison.Ordinal);

    private async Task<OrdenMercadoPago?> EnviarAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.AccessTokenPrueba!.Trim());
        using var respuesta = await http.SendAsync(request, ct);
        if (request.Method == HttpMethod.Get && respuesta.StatusCode == HttpStatusCode.NotFound)
            return null;

        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<OrdenMercadoPago>(cancellationToken: ct)
            ?? throw new JsonException("Mercado Pago devolvió una orden vacía.");
    }
}

internal sealed record OrdenMercadoPago(
    string? Id,
    string? Type,
    string? Status,
    [property: JsonPropertyName("status_detail")] string? StatusDetail,
    [property: JsonPropertyName("external_reference")] string? ExternalReference,
    [property: JsonPropertyName("total_amount")] string? TotalAmount,
    [property: JsonPropertyName("total_paid_amount")] string? TotalPaidAmount,
    string? Currency,
    [property: JsonPropertyName("checkout_url")] string? CheckoutUrl);
