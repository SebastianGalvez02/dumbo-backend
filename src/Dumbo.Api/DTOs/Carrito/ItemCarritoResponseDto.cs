using Dumbo.Api.DTOs.Productos;

namespace Dumbo.Api.DTOs.Carrito;

public record ItemCarritoResponseDto(ProductoResponseDto Producto, int Cantidad);
