using System.Security.Claims;
using Dumbo.Api.DTOs.Reportes;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using MySqlConnector;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(Rol.Administrador))]
public class ReportesController(IReporteService reportes, IUsuarioRepository usuarios,
    ILogger<ReportesController> logger) : ControllerBase
{
    [HttpGet("ventas")]
    public IActionResult Ventas([FromQuery] FiltroVentasDto filtro) => Consultar(() => reportes.Ventas(filtro));

    [HttpGet("productos-mas-vendidos")]
    public IActionResult ProductosMasVendidos([FromQuery] FiltroVentasDto filtro) =>
        Consultar(() => reportes.ProductosMasVendidos(filtro));

    [HttpGet("inventario")]
    public IActionResult Inventario() => Consultar(reportes.Inventario);

    private IActionResult Consultar<T>(Func<T> consulta)
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ||
            usuarios.ObtenerPorId(id) is not { Rol: Rol.Administrador, Habilitado: true, DebeCambiarContrasena: false })
            return Forbid();

        try
        {
            return Ok(consulta());
        }
        catch (Exception ex) when (ex is MySqlException or InvalidOperationException)
        {
            logger.LogError(ex, "No se pudo consultar la base de reportes");
            return StatusCode(503, new { mensaje = "Los reportes no están disponibles en este momento" });
        }
    }
}
