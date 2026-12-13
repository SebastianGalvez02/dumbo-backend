using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Carrito;

public class AgregarProductoCarritoDto
{
    [Required(ErrorMessage = "El código es obligatorio")]
    public string Codigo { get; init; } = string.Empty;

    [Required(ErrorMessage = "La cantidad es obligatoria")]
    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a cero")]
    public int? Cantidad { get; init; }
}
