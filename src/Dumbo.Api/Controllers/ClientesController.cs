using System.Security.Claims;
using Dumbo.Api.DTOs.Clientes;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(Rol.Trabajador))]
public class ClientesController : ControllerBase
{
    private readonly IRegistroService _registroService;
    private readonly IClienteService _clienteService;
    private readonly IUsuarioRepository _usuarios;

    public ClientesController(IRegistroService registroService, IClienteService clienteService,
        IUsuarioRepository usuarios)
    {
        _registroService = registroService;
        _clienteService = clienteService;
        _usuarios = usuarios;
    }

    [HttpGet]
    public IActionResult Listar()
    {
        if (!TrabajadorHabilitado())
            return Forbid();

        var clientes = _clienteService.Listar();
        return clientes.Count == 0 ? Ok(new { mensaje = "No hay clientes para mostrar" }) : Ok(clientes);
    }

    [HttpPut("{id:int}")]
    public IActionResult Editar(int id, [FromBody] EditarClienteDto request)
    {
        if (!TrabajadorHabilitado())
            return Forbid();

        return Responder(_clienteService.Editar(id, request));
    }

    [HttpPatch("{id:int}/estado")]
    public IActionResult CambiarEstado(int id, [FromBody] CambiarEstadoClienteDto request)
    {
        if (!TrabajadorHabilitado())
            return Forbid();

        return Responder(_clienteService.CambiarEstado(id, request.Habilitado!.Value));
    }

    /// <summary>Un trabajador registra un cliente manualmente.</summary>
    [HttpPost]
    public IActionResult Registrar([FromBody] RegistrarClienteDto request)
    {
        var cliente = _registroService.RegistrarCliente(request);

        if (cliente is null)
        {
            return Conflict(new { mensaje = "El correo electrónico ya está registrado" });
        }

        return StatusCode(StatusCodes.Status201Created, cliente);
    }

    private IActionResult Responder(ResultadoGestion resultado) => resultado switch
    {
        ResultadoGestion.Exitoso => NoContent(),
        ResultadoGestion.CorreoDuplicado => Conflict(new { mensaje = "El correo electrónico ya está registrado" }),
        ResultadoGestion.NoEncontrado => NotFound(new { mensaje = "Cliente no encontrado" }),
        _ => throw new InvalidOperationException("Resultado de gestión desconocido")
    };

    private bool TrabajadorHabilitado()
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return false;

        return _usuarios.ObtenerPorId(id) is { Habilitado: true, DebeCambiarContrasena: false, Rol: Rol.Trabajador };
    }
}
