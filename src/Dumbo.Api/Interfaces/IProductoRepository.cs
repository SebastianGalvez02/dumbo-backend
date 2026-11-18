using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IProductoRepository
{
    bool Crear(Producto producto);
}
