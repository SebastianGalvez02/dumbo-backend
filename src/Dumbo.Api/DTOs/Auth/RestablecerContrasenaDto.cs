using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Auth;

public class RestablecerContrasenaDto
{
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El token es obligatorio")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    public string ContrasenaNueva { get; set; } = string.Empty;
}
