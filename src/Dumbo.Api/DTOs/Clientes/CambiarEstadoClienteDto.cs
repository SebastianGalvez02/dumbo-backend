using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Clientes;

public class CambiarEstadoClienteDto
{
    [Required(ErrorMessage = "El estado es obligatorio")]
    public bool? Habilitado { get; init; }
}
