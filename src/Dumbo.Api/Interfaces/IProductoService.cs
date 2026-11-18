using Dumbo.Api.DTOs.Productos;

namespace Dumbo.Api.Interfaces;

public interface IProductoService
{
    ProductoResponseDto? Crear(CrearProductoDto request);
}
