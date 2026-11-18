using Dumbo.Api.DTOs.Trabajadores;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Authorize(Roles = nameof(Rol.Administrador))]
public class TrabajadoresController : ControllerBase
{
    private readonly ITrabajadorService _trabajadores;

    public TrabajadoresController(ITrabajadorService trabajadores)
    {
        _trabajadores = trabajadores;
    }

    [HttpGet]
    public IActionResult Listar() => Ok(_trabajadores.Listar());

    [HttpPost]
    public IActionResult Crear([FromBody] CrearTrabajadorDto request)
    {
        var trabajador = _trabajadores.Crear(request);
        if (trabajador is null)
            return CorreoDuplicado();

        return StatusCode(StatusCodes.Status201Created, trabajador);
    }

    [HttpPut("{id:int}")]
    public IActionResult Editar(int id, [FromBody] EditarTrabajadorDto request)
    {
        return Responder(_trabajadores.Editar(id, request));
    }

    [HttpPatch("{id:int}/estado")]
    public IActionResult CambiarEstado(int id, [FromBody] CambiarEstadoTrabajadorDto request)
    {
        return Responder(_trabajadores.CambiarEstado(id, request.Habilitado!.Value));
    }

    private IActionResult Responder(ResultadoGestion resultado) => resultado switch
    {
        ResultadoGestion.Exitoso => NoContent(),
        ResultadoGestion.CorreoDuplicado => CorreoDuplicado(),
        ResultadoGestion.NoEncontrado => NotFound(new { mensaje = "Trabajador no encontrado" }),
        _ => throw new InvalidOperationException("Resultado de gestión desconocido")
    };

    private IActionResult CorreoDuplicado() =>
        Conflict(new { mensaje = "El correo electrónico ya está registrado" });
}
