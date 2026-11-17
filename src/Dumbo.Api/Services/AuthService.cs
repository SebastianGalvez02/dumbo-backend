using System.Security.Cryptography;
using Dumbo.Api.DTOs.Auth;
using Dumbo.Api.Helpers;
using Dumbo.Api.Integrations.Email;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Dumbo.Api.Services;

public class AuthService : IAuthService
{
    private const int MinutosValidezRecuperacion = 30;

    private readonly IUsuarioRepository _usuarioRepository;
    private readonly ITokenService _tokenService;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<Usuario> _hasher = new();

    public AuthService(
        IUsuarioRepository usuarioRepository,
        ITokenService tokenService,
        IEmailService emailService,
        IConfiguration config)
    {
        _usuarioRepository = usuarioRepository;
        _tokenService = tokenService;
        _emailService = emailService;
        _config = config;
    }

    public LoginResultado IniciarSesion(LoginRequestDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorCorreo(request.Correo);

        // Usuario no existe o contraseña incorrecta.
        if (usuario is null || !ContrasenaCorrecta(usuario, request.Contrasena))
        {
            return new LoginResultado(LoginEstado.CredencialesIncorrectas);
        }

        // Usuario deshabilitado no puede iniciar sesión.
        if (!usuario.Habilitado)
        {
            return new LoginResultado(LoginEstado.UsuarioDeshabilitado);
        }

        var token = _tokenService.GenerarToken(usuario);

        return new LoginResultado(LoginEstado.Exitoso, new LoginResponseDto
        {
            Id = usuario.Id,
            Nombres = usuario.Nombres,
            Apellidos = usuario.Apellidos,
            Correo = usuario.Correo,
            Rol = usuario.Rol.ToString(),
            DebeCambiarContrasena = usuario.DebeCambiarContrasena,
            Token = token.Token,
            Expira = token.Expira
        });
    }

    public CambioContrasenaResultado CambiarContrasena(int usuarioId, CambiarContrasenaDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorId(usuarioId);

        if (usuario is null || !usuario.Habilitado)
        {
            return CambioContrasenaResultado.UsuarioNoValido;
        }

        if (!ContrasenaCorrecta(usuario, request.ContrasenaActual))
        {
            return CambioContrasenaResultado.ContrasenaActualIncorrecta;
        }

        if (!ValidadorContrasena.EsSegura(request.ContrasenaNueva))
        {
            return CambioContrasenaResultado.NoCumpleEstandares;
        }

        GuardarNuevaContrasena(usuario, request.ContrasenaNueva);
        return CambioContrasenaResultado.Exitoso;
    }

    public void SolicitarRecuperacion(RecuperarContrasenaDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorCorreo(request.Correo);

        // No se revela si el correo existe: simplemente no se envía nada
        if (usuario is null || !usuario.Habilitado)
        {
            return;
        }

        usuario.TokenRecuperacion = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        usuario.TokenRecuperacionExpira = DateTime.UtcNow.AddMinutes(MinutosValidezRecuperacion);
        _usuarioRepository.Actualizar(usuario);

        var enlace = $"{_config["Frontend:Url"]}/restablecer-contrasena" +
                     $"?correo={Uri.EscapeDataString(usuario.Correo)}&token={usuario.TokenRecuperacion}";

        _emailService.Enviar(
            usuario.Correo,
            "Recuperación de contraseña - Dumbo Supermercados",
            $"Hola {usuario.Nombres},\n\n" +
            $"Para restablecer tu contraseña ingresa al siguiente enlace:\n{enlace}\n\n" +
            $"El enlace expira en {MinutosValidezRecuperacion} minutos. " +
            "Si no solicitaste este cambio, ignora este correo.");
    }

    public RestablecimientoResultado RestablecerContrasena(RestablecerContrasenaDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorCorreo(request.Correo);

        if (usuario is null ||
            usuario.TokenRecuperacion is null ||
            usuario.TokenRecuperacion != request.Token ||
            usuario.TokenRecuperacionExpira < DateTime.UtcNow)
        {
            return RestablecimientoResultado.TokenInvalido;
        }

        if (!ValidadorContrasena.EsSegura(request.ContrasenaNueva))
        {
            return RestablecimientoResultado.NoCumpleEstandares;
        }

        GuardarNuevaContrasena(usuario, request.ContrasenaNueva);
        return RestablecimientoResultado.Exitoso;
    }

    private bool ContrasenaCorrecta(Usuario usuario, string contrasena)
    {
        return _hasher.VerifyHashedPassword(usuario, usuario.ContrasenaHash, contrasena)
               != PasswordVerificationResult.Failed;
    }

    private void GuardarNuevaContrasena(Usuario usuario, string contrasenaNueva)
    {
        usuario.ContrasenaHash = _hasher.HashPassword(usuario, contrasenaNueva);
        usuario.DebeCambiarContrasena = false;
        usuario.TokenRecuperacion = null;
        usuario.TokenRecuperacionExpira = null;
        _usuarioRepository.Actualizar(usuario);
    }
}
