using System.ComponentModel.DataAnnotations;
using Dumbo.Api.Helpers;

namespace Dumbo.Api.DTOs.Clientes;

public class RegistrarClienteDto
{
    [Required(ErrorMessage = "Los nombres son obligatorios")]
    [MaxLength(255)]
    public string Nombres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [MaxLength(255)]
    public string Apellidos { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    [RegularExpression(@"^\+?56[\s-]?9[\s-]?\d{4}[\s-]?\d{4}$",
        ErrorMessage = "El número de teléfono ingresado no es válido")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    [RegularExpression(ValidadorCorreo.Patron, ErrorMessage = "El correo no tiene un formato válido")]
    [MaxLength(254)]
    public string Correo { get; set; } = string.Empty;
}
