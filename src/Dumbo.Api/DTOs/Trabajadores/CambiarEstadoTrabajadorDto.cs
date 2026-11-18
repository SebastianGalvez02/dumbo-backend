using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Trabajadores;

public class CambiarEstadoTrabajadorDto
{
    [Required(ErrorMessage = "El estado es obligatorio")]
    public bool? Habilitado { get; set; }
}
