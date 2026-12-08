using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IProductoRepository
{
    List<Producto> Listar();
    bool Crear(Producto producto);
}
