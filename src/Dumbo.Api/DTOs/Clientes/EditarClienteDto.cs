using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Clientes;

public class EditarClienteDto
{
    [Required(ErrorMessage = "Los nombres son obligatorios")]
    public string Nombres { get; init; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    public string Apellidos { get; init; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    [RegularExpression(@"^\+56[\s-]?9[\s-]?\d{4}[\s-]?\d{4}$", ErrorMessage = "El número de teléfono ingresado no es válido")]
    public string Telefono { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    [MaxLength(254)]
    public string Correo { get; init; } = string.Empty;
}
