using System.Security.Cryptography;
using System.Text;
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

        return _usuarioRepository.CambiarContrasena(usuario, _hasher.HashPassword(usuario, request.ContrasenaNueva))
            ? CambioContrasenaResultado.Exitoso
            : CambioContrasenaResultado.ContrasenaActualIncorrecta;
    }

    public void SolicitarRecuperacion(RecuperarContrasenaDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorCorreo(request.Correo);

        // No se revela si el correo existe: simplemente no se envía nada
        if (usuario is null || !usuario.Habilitado)
        {
            return;
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expira = DateTime.UtcNow.AddMinutes(MinutosValidezRecuperacion);
        if (!_usuarioRepository.GuardarRecuperacion(usuario, HashToken(token), expira)) return;

        var enlace = $"{_config["Frontend:Url"]}/restablecer-contrasena" +
                     $"?correo={Uri.EscapeDataString(usuario.Correo)}&token={token}";

        _emailService.Enviar(
            usuario.Correo,
            "Recuperación de contraseña - Dumbo Supermercados",
            $"Hola {usuario.Nombres},\n\n" +
            $"Para restablecer tu contraseña ingresa al siguiente enlace:\n{enlace}\n\n" +
            $"El enlace expira en {MinutosValidezRecuperacion} minutos. " +
            "Si no solicitaste este cambio, ignora este correo.",
            PlantillasCorreo.Recuperacion(usuario.Nombres, enlace, MinutosValidezRecuperacion));
    }

    public RestablecimientoResultado RestablecerContrasena(RestablecerContrasenaDto request)
    {
        var usuario = _usuarioRepository.ObtenerPorCorreo(request.Correo);

        var tokenHash = HashToken(request.Token);
        if (usuario is null || !usuario.Habilitado ||
            usuario.TokenRecuperacionHash != tokenHash ||
            usuario.TokenRecuperacionExpira <= DateTime.UtcNow)
        {
            return RestablecimientoResultado.TokenInvalido;
        }

        if (!ValidadorContrasena.EsSegura(request.ContrasenaNueva))
        {
            return RestablecimientoResultado.NoCumpleEstandares;
        }

        return _usuarioRepository.CambiarContrasena(usuario, _hasher.HashPassword(usuario, request.ContrasenaNueva), tokenHash)
            ? RestablecimientoResultado.Exitoso
            : RestablecimientoResultado.TokenInvalido;
    }

    private bool ContrasenaCorrecta(Usuario usuario, string contrasena)
    {
        return _hasher.VerifyHashedPassword(usuario, usuario.ContrasenaHash, contrasena)
               != PasswordVerificationResult.Failed;
    }

    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
