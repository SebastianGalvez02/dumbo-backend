using Dumbo.Api.DTOs.Clientes;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(Rol.Trabajador))]
public class ClientesController : ControllerBase
{
    private readonly IRegistroService _registroService;

    public ClientesController(IRegistroService registroService)
    {
        _registroService = registroService;
    }

    [HttpGet]
    public IActionResult Listar() => Ok(_registroService.ListarClientes());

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
}
