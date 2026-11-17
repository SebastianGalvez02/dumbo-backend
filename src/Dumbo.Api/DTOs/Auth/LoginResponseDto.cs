namespace Dumbo.Api.DTOs.Auth;

public class LoginResponseDto
{
    public int Id { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public bool DebeCambiarContrasena { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime Expira { get; set; }
}
