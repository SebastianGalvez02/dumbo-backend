using Dumbo.Api.DTOs.Auth;

namespace Dumbo.Api.Interfaces;

public interface IAuthService
{
    LoginResultado IniciarSesion(LoginRequestDto request);
    CambioContrasenaResultado CambiarContrasena(int usuarioId, CambiarContrasenaDto request);
    void SolicitarRecuperacion(RecuperarContrasenaDto request);
    RestablecimientoResultado RestablecerContrasena(RestablecerContrasenaDto request);
}

public enum LoginEstado
{
    Exitoso,
    CredencialesIncorrectas,
    UsuarioDeshabilitado
}

public record LoginResultado(LoginEstado Estado, LoginResponseDto? Usuario = null);

public enum CambioContrasenaResultado
{
    Exitoso,
    UsuarioNoValido,
    ContrasenaActualIncorrecta,
    NoCumpleEstandares
}

public enum RestablecimientoResultado
{
    Exitoso,
    TokenInvalido,
    NoCumpleEstandares
}
