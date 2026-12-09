using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Productos;

public class CrearProductoDto
{
    [Required(ErrorMessage = "El código es obligatorio")]
    [MaxLength(255)]
    public string Codigo { get; init; } = string.Empty;
    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; init; } = string.Empty;
    [Required(ErrorMessage = "La categoría es obligatoria")]
    public string Categoria { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? Marca { get; init; }
    public string? Imagen { get; init; }
    [Required(ErrorMessage = "El precio es obligatorio")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "El precio no puede ser negativo")]
    public decimal? Precio { get; init; }
    [Required(ErrorMessage = "El stock es obligatorio")]
    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo")]
    public int? Stock { get; init; }
}
