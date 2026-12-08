namespace Dumbo.Api.Models;

public class Producto
{
    public int Id { get; set; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? Marca { get; init; }
    public string? Imagen { get; init; }
    public decimal Precio { get; init; }
    public int Stock { get; init; }
}
