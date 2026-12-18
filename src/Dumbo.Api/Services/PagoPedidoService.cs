
using System.Globalization;
using Dumbo.Api.DTOs.Pedidos;
using Dumbo.Api.Integrations.Pagos;
using Dumbo.Api.Repositories;

namespace Dumbo.Api.Services;

public sealed class PagoPedidoService(PedidoRepository pedidos, MercadoPagoClient mercadoPago, IConfiguration config)
{
    public bool CheckoutConfigurado => mercadoPago.CheckoutConfigurado;

    public async Task<PedidoDto> IniciarAsync(int clienteId, string correo, PedidoDto pedido, CancellationToken ct)
    {
        if (pedido.Estado == "Pagado")
            return pedido;

        if (pedido.Estado != "Pendiente")
            throw new PedidoNoPagableException("El pedido no admite pagos.");

        if (pedido.Moneda != "CLP" || pedido.Total <= 0 || pedido.Total > 999999999999999999m ||
            pedido.Total != decimal.Truncate(pedido.Total) || pedido.Detalles.Count > 100 ||
            pedido.Detalles.Any(x => x.PrecioUnitario != decimal.Truncate(x.PrecioUnitario) ||
                string.IsNullOrWhiteSpace(x.Nombre)))
            throw new PedidoNoPagableException("Checkout Pro requiere un total positivo en pesos enteros y hasta 100 ítems con nombre.");

        if (correo.Length > 128)
            throw new PedidoNoPagableException("El correo del cliente es demasiado largo para Checkout Pro.");

        var referencia = Guid.NewGuid().ToString("D");
        var urlRetorno = $"{config["Frontend:Url"]?.TrimEnd('/')}/catalogo";
        var solicitud = MercadoPagoClient.CrearSolicitud(referencia, correo, pedido, urlRetorno);
        var intento = await pedidos.ObtenerOCrearIntentoAsync(clienteId, pedido, referencia, solicitud, ct);
        if (intento is null)
        {
            var actual = await pedidos.ObtenerAsync(clienteId, pedido.Id, ct);
            return actual is { Estado: "Pagado" } ? actual
                : throw new PedidoNoPagableException("El pedido no admite otro intento de pago.");
        }

        if (intento.CheckoutUrl is null)
        {
            var orden = await mercadoPago.CrearAsync(intento.Referencia, intento.Solicitud, ct);
            if (!MercadoPagoClient.EsOrdenDePrueba(orden.Id) || !MercadoPagoClient.EsCheckoutChile(orden.CheckoutUrl))
                throw new HttpRequestException("Mercado Pago no devolvió un checkout de prueba de Chile.");

            await AplicarOrdenAsync(intento, orden.Id!, orden, orden.CheckoutUrl, ct);
        }
        else
        {
            // Permite recuperar el estado si el comprador vuelve a intentar y faltó un webhook.
            var orden = await ConsultarOrdenAsync(intento.OrdenId!, ct);

            // Si el comprador volvió sin pagar (checkout abandonado o tarjeta rechazada),
            // se cancela la orden para que no se pueda pagar después y el pedido quede rechazado.
            if (orden is { Status: "created" } or { Status: "action_required", StatusDetail: "waiting_retry" })
            {
                try
                {
                    orden = await mercadoPago.CancelarAsync(intento.OrdenId!, ct);
                }
                catch (HttpRequestException)
                {
                    // Si el pago se aprobó justo antes de cancelar, se usa el estado más reciente.
                    orden = await ConsultarOrdenAsync(intento.OrdenId!, ct);
                }
            }

            await AplicarOrdenAsync(intento, intento.OrdenId!, orden, null, ct);
        }

        return (await pedidos.ObtenerAsync(clienteId, pedido.Id, ct))!;
    }

    public async Task ProcesarWebhookAsync(string ordenId, CancellationToken ct)
    {
        var orden = await ConsultarOrdenAsync(ordenId, ct);
        if (orden.ExternalReference is not { } referencia || !Guid.TryParseExact(referencia, "D", out _))
            return;

        var intento = await pedidos.ObtenerIntentoAsync(referencia, ct);
        if (intento is not null)
            await AplicarOrdenAsync(intento, ordenId, orden, null, ct);
    }

    private async Task<OrdenMercadoPago> ConsultarOrdenAsync(string ordenId, CancellationToken ct) =>
        await mercadoPago.ObtenerAsync(ordenId, ct)
        ?? throw new HttpRequestException("Mercado Pago todavía no devuelve la orden solicitada.");

    private async Task AplicarOrdenAsync(
        IntentoMercadoPago intento, string ordenId, OrdenMercadoPago orden, string? checkoutUrl, CancellationToken ct)
    {
        if (!string.Equals(ordenId, orden.Id, StringComparison.OrdinalIgnoreCase) || orden.Type != "online" ||
            orden.ExternalReference != intento.Referencia || orden.Currency != intento.Moneda ||
            !MontoCoincide(orden.TotalAmount, intento.Importe) ||
            !await pedidos.VincularOrdenAsync(intento.Id, orden.Id!, checkoutUrl, ct))
            throw new HttpRequestException("La orden de Mercado Pago no coincide con el intento local.");

        if (intento.Estado != "Pendiente")
            return;

        switch (orden.Status, orden.StatusDetail)
        {
            case ("processed", "accredited"):
                if (!MontoCoincide(orden.TotalPaidAmount, intento.Importe))
                    throw new HttpRequestException("El monto acreditado no coincide con el importe del pedido.");

                await pedidos.ResolverPagoAsync(intento, "Aprobado", ct);
                break;
            case ("failed" or "canceled" or "expired", _):
                await pedidos.ResolverPagoAsync(intento, "Rechazado", ct);
                break;
        }
    }

    private static bool MontoCoincide(string? importe, decimal esperado) =>
        decimal.TryParse(importe, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var monto) &&
        monto == esperado;
}

internal sealed class PedidoNoPagableException(string mensaje) : Exception(mensaje);
