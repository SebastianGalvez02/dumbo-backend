using Dumbo.Api.DTOs.Productos;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Dumbo.Api.Services;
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

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Listar() => Ok(_productos.Listar());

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

    [HttpPost("importar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public IActionResult Importar([FromForm] IFormFile archivo,
        [FromServices] ImportacionProductosService importacion)
    {
        if (archivo.Length == 0)
            return BadRequest(new { mensaje = "El archivo está vacío" });
        if (archivo.Length > 5 * 1024 * 1024)
            return StatusCode(StatusCodes.Status413PayloadTooLarge,
                new { mensaje = "El archivo supera el máximo de 5 MiB" });

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (extension is not (".csv" or ".xlsx"))
            return BadRequest(new { mensaje = "Seleccione un archivo CSV o Excel (.xlsx)" });

        try
        {
            using var contenido = archivo.OpenReadStream();
            return Ok(importacion.Importar(contenido, extension));
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}
