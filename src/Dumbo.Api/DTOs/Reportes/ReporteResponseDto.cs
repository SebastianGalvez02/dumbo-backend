namespace Dumbo.Api.DTOs.Reportes;

public record VentaDiariaDto(DateOnly FechaUtc, string Moneda, long Pedidos, decimal Importe);
public record ProductoVendidoDto(string ClaveArticulo, string Nombre, string Moneda, long Unidades, decimal Importe);
public record InventarioCategoriaDto(string Categoria, long Articulos, long StockDisponible);
