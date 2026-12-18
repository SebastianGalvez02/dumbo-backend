
using System.Text.Json;
using Dumbo.Api.Integrations.Pagos;
using Dumbo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace Dumbo.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/webhooks/mercadopago")]
public sealed class MercadoPagoWebhookController(
    PagoPedidoService pagos, MercadoPagoClient mercadoPago, IOptions<MercadoPagoOptions> options,
    ILogger<MercadoPagoWebhookController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Recibir(CancellationToken ct)
    {
        if (!mercadoPago.WebhookConfigurado)
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        var ids = Request.Query["data.id"];
        var requestIds = Request.Headers["x-request-id"];
        var firmas = Request.Headers["x-signature"];
        if (ids.Count != 1 || requestIds.Count != 1 || firmas.Count != 1 ||
            string.IsNullOrWhiteSpace(ids[0]) ||
            !FirmaMercadoPago.EsValida(ids[0]!, requestIds[0]!, firmas[0]!, options.Value.FirmaWebhook!.Trim()))
            return Unauthorized();

        if (!MercadoPagoClient.EsOrdenDePrueba(ids[0]))
            return Ok();

        try
        {
            // Confirmar recepción solo después de persistir, para que se reintente si falla la consulta o la BD.
            await pagos.ProcesarWebhookAsync(ids[0]!, ct);
            return Ok();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or MySqlException ||
            (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "No se pudo conciliar la notificación de la orden de prueba {OrdenId}.", ids[0]);
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
