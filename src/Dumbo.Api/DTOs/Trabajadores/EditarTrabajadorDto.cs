using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Trabajadores;

public class EditarTrabajadorDto
{
    [Required(ErrorMessage = "Los nombres son obligatorios")]
    public string Nombres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    public string Apellidos { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido")]
    public string Correo { get; set; } = string.Empty;
}
