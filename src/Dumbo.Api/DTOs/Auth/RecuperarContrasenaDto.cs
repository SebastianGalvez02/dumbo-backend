using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Auth;

public class RecuperarContrasenaDto
{
    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Correo { get; set; } = string.Empty;
}
