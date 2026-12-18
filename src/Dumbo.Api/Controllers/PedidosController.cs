
using System.Security.Claims;
using System.Text.Json;
using Dumbo.Api.DTOs.Pedidos;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Dumbo.Api.Repositories;
using Dumbo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using MySqlConnector;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/pedidos")]
[Authorize]
[Authorize(Roles = nameof(Rol.Cliente))]
public sealed class PedidosController(
    PedidoRepository pedidos, PagoPedidoService pagos, IUsuarioRepository usuarios,
    ILogger<PedidosController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Crear(CrearPedidoDto request, CancellationToken ct)
    {
        var cliente = ObtenerCliente();
        if (cliente is null)
            return Forbid();

        if (request.ClaveCompra == Guid.Empty)
            return BadRequest(new { mensaje = "Indica un UUID de compra válido." });

        try
        {
            var id = await pedidos.PrepararAsync(cliente.Id, request.ClaveCompra, ct);
            var pedido = await pedidos.ObtenerAsync(cliente.Id, id, ct);
            return CreatedAtAction(nameof(Obtener), new { id }, pedido);
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        var cliente = ObtenerCliente();
        if (cliente is null)
            return Forbid();

        return Ok(await pedidos.ListarAsync(cliente.Id, ct));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Obtener(long id, CancellationToken ct)
    {
        var cliente = ObtenerCliente();
        if (cliente is null)
            return Forbid();

        var pedido = await pedidos.ObtenerAsync(cliente.Id, id, ct);
        return pedido is null ? NotFound() : Ok(pedido);
    }

    [HttpPost("{id:long}/pago")]
    public async Task<IActionResult> CrearPago(long id, CancellationToken ct)
    {
        var cliente = ObtenerCliente();
        if (cliente is null)
            return Forbid();

        var pedido = await pedidos.ObtenerAsync(cliente.Id, id, ct);
        if (pedido is null)
            return NotFound();

        if (!pagos.CheckoutConfigurado)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Mercado Pago de prueba sin configurar.");

        try
        {
            return Ok(await pagos.IniciarAsync(cliente.Id, cliente.Correo, pedido, ct));
        }
        catch (PedidoNoPagableException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException ||
            (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "No se pudo iniciar o consultar el pago de prueba del pedido {PedidoId}.", id);
            return Problem(statusCode: StatusCodes.Status502BadGateway, title: "No se pudo obtener el checkout de prueba.");
        }
    }

    [HttpPost("{id:long}/cancelacion")]
    public async Task<IActionResult> Cancelar(long id, CancellationToken ct)
    {
        var cliente = ObtenerCliente();
        if (cliente is null)
            return Forbid();

        if (await pedidos.ObtenerAsync(cliente.Id, id, ct) is null)
            return NotFound();

        try
        {
            await pedidos.CancelarAsync(id, ct);
            return NoContent();
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    private Usuario? ObtenerCliente()
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return null;

        var cliente = usuarios.ObtenerPorId(id);
        return cliente is { Habilitado: true, DebeCambiarContrasena: false, Rol: Rol.Cliente } ? cliente : null;
    }
}
