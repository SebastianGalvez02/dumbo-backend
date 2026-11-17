using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Auth;

public class CambiarContrasenaDto
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria")]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    public string ContrasenaNueva { get; set; } = string.Empty;
}
