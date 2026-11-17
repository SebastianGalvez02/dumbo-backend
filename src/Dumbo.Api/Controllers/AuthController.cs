using System.Security.Claims;
using Dumbo.Api.DTOs.Auth;
using Dumbo.Api.Helpers;
using Dumbo.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Dumbo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequestDto request)
    {
        var resultado = _authService.IniciarSesion(request);

        return resultado.Estado switch
        {
            LoginEstado.Exitoso => Ok(resultado.Usuario),
            LoginEstado.UsuarioDeshabilitado => StatusCode(403,
                new { mensaje = "Usuario deshabilitado" }),
            _ => Unauthorized(new { mensaje =
                "Las credenciales de acceso son incorrectas o el usuario no está registrado en el sistema" })
        };
    }

    [Authorize]
    [HttpGet("yo")]
    public IActionResult Yo()
    {
        return Ok(new
        {
            id = User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            nombre = User.Identity?.Name,
            correo = User.FindFirstValue(JwtRegisteredClaimNames.Email),
            rol = User.FindFirstValue("role")
        });
    }

    [Authorize(Policy = Politicas.PermiteCambioPendiente)]
    [HttpPost("cambiar-contrasena")]

    public IActionResult CambiarContrasena([FromBody] CambiarContrasenaDto request)
    {
        var usuarioId = int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var resultado = _authService.CambiarContrasena(usuarioId, request);

        return resultado switch
        {
            CambioContrasenaResultado.Exitoso =>
                Ok(new { mensaje = "Contraseña actualizada correctamente" }),
            CambioContrasenaResultado.ContrasenaActualIncorrecta =>
                BadRequest(new { mensaje = "La contraseña actual es incorrecta" }),
            CambioContrasenaResultado.NoCumpleEstandares =>
                BadRequest(new { mensaje = ValidadorContrasena.MensajeError }),
            _ => Unauthorized(new { mensaje = "Usuario no válido" })
        };
    }

    [HttpPost("recuperar-contrasena")]
    public IActionResult RecuperarContrasena([FromBody] RecuperarContrasenaDto request)
    {
        _authService.SolicitarRecuperacion(request);
        return Ok(new { mensaje =
            "Si el correo está registrado, recibirás un enlace para restablecer tu contraseña" });
    }

    [HttpPost("restablecer-contrasena")]
    public IActionResult RestablecerContrasena([FromBody] RestablecerContrasenaDto request)
    {
        var resultado = _authService.RestablecerContrasena(request);

        return resultado switch
        {
            RestablecimientoResultado.Exitoso =>
                Ok(new { mensaje = "Contraseña restablecida correctamente" }),
            RestablecimientoResultado.NoCumpleEstandares =>
                BadRequest(new { mensaje = ValidadorContrasena.MensajeError }),
            _ => BadRequest(new { mensaje = "El enlace de recuperación no es válido o ha expirado" })
        };
    }
}
