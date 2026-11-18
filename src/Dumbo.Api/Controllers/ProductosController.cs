using Dumbo.Api.DTOs.Productos;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Authorize(Roles = nameof(Rol.Trabajador))]
public class ProductosController : ControllerBase
{
    private readonly IProductoService _productos;

    public ProductosController(IProductoService productos)
    {
        _productos = productos;
    }

    [HttpPost]
    public IActionResult Crear([FromBody] CrearProductoDto request)
    {
        var producto = _productos.Crear(request);
        if (producto is null)
        {
            return Conflict(new { mensaje = "El código del producto ya está registrado" });
        }

        return StatusCode(StatusCodes.Status201Created, producto);
    }
}
