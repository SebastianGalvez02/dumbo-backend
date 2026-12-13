using Dumbo.Api.DTOs.Productos;

namespace Dumbo.Api.Interfaces;

public interface IProductoService
{
    List<ProductoResponseDto> Listar();
    ProductoResponseDto? Crear(CrearProductoDto request);
}
