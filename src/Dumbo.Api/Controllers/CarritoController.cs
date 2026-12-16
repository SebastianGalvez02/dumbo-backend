using System.Security.Claims;
using Dumbo.Api.DTOs.Carrito;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Authorize(Roles = nameof(Rol.Cliente))]
public class CarritoController(ICarritoService carrito, IUsuarioRepository usuarios) : ControllerBase
{
    [HttpGet]
    public IActionResult Obtener()
    {
        var clienteId = ObtenerClienteId();
        return clienteId is null ? Forbid() : Ok(carrito.Obtener(clienteId.Value));
    }

    [HttpPost]
    public IActionResult Agregar([FromBody] AgregarProductoCarritoDto request)
    {
        var clienteId = ObtenerClienteId();
        if (clienteId is null)
            return Forbid();

        return carrito.Agregar(clienteId.Value, request) switch
        {
            ResultadoAgregarCarrito.Exitoso => Ok(new { mensaje = "Producto agregado al carrito correctamente" }),
            ResultadoAgregarCarrito.ProductoNoDisponible => NotFound(new { mensaje = "Producto no disponible" }),
            ResultadoAgregarCarrito.StockInsuficiente => BadRequest(new { mensaje = "La cantidad solicitada supera el stock disponible" }),
            _ => BadRequest(new { mensaje = "La cantidad debe ser mayor a cero" })
        };
    }

    private int? ObtenerClienteId()
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return null;

        var cliente = usuarios.ObtenerPorId(id);
        return cliente is { Habilitado: true, DebeCambiarContrasena: false, Rol: Rol.Cliente } ? id : null;
    }

    [HttpDelete]
    public IActionResult Eliminar(
        [FromQuery] string codigo,
        [FromQuery, Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a cero")] int? cantidad)
    {
        var clienteId = ObtenerClienteId();
        if (clienteId is null)
            return Forbid();

        return carrito.Eliminar(clienteId.Value, codigo, cantidad)
            ? NoContent()
            : NotFound(new { mensaje = "El producto no está en tu carrito" });
    }
}
