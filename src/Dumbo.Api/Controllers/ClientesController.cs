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
[Authorize(Roles = nameof(Rol.Trabajador) + "," + nameof(Rol.Administrador))]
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
        if (!UsuarioHabilitado(Rol.Trabajador) && !UsuarioHabilitado(Rol.Administrador))
            return Forbid();

        var clientes = _clienteService.Listar();
        return clientes.Count == 0 ? Ok(new { mensaje = "No hay clientes para mostrar" }) : Ok(clientes);
    }

    [HttpPut("{id:int}")]
    public IActionResult Editar(int id, [FromBody] EditarClienteDto request)
    {
        var administrador = UsuarioHabilitado(Rol.Administrador);
        if (!administrador && !UsuarioHabilitado(Rol.Trabajador))
            return Forbid();

        return Responder(_clienteService.Editar(id, request, administrador));
    }

    [HttpPatch("{id:int}/estado")]
    public IActionResult CambiarEstado(int id, [FromBody] CambiarEstadoClienteDto request)
    {
        if (!UsuarioHabilitado(Rol.Trabajador))
            return Forbid();

        return Responder(_clienteService.CambiarEstado(id, request.Habilitado!.Value));
    }

    /// <summary>Un trabajador registra un cliente manualmente.</summary>
    [HttpPost]
    public IActionResult Registrar([FromBody] RegistrarClienteDto request)
    {
        if (!UsuarioHabilitado(Rol.Trabajador))
            return Forbid();

        var resultado = _registroService.RegistrarCliente(request);

        if (resultado is null)
        {
            return Conflict(new { mensaje = "El correo electrónico ya está registrado. Si no puedes acceder, usa la recuperación de contraseña." });
        }

        var cliente = resultado.Cliente;
        return StatusCode(StatusCodes.Status201Created, new
        {
            cliente.Id, cliente.Nombres, cliente.Apellidos, cliente.Telefono, cliente.Correo, cliente.Habilitado,
            correoEnviado = resultado.CorreoEnviado,
            mensaje = resultado.Mensaje
        });
    }

    private IActionResult Responder(ResultadoGestion resultado) => resultado switch
    {
        ResultadoGestion.Exitoso => NoContent(),
        ResultadoGestion.CorreoDuplicado => Conflict(new { mensaje = "El correo electrónico ya está registrado" }),
        ResultadoGestion.CorreoNoPermitido => StatusCode(403, new { mensaje = "Solo un administrador puede modificar el correo del cliente" }),
        ResultadoGestion.NoEncontrado => NotFound(new { mensaje = "Cliente no encontrado" }),
        _ => throw new InvalidOperationException("Resultado de gestión desconocido")
    };

    private bool UsuarioHabilitado(Rol rol)
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return false;

        return User.IsInRole(rol.ToString()) &&
            _usuarios.ObtenerPorId(id) is { Habilitado: true, DebeCambiarContrasena: false } usuario && usuario.Rol == rol;
    }
}
