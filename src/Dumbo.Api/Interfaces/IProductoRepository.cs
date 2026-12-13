using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IProductoRepository
{
    List<Producto> Listar();
    Producto? ObtenerPorCodigo(string codigo);
    bool Crear(Producto producto);
}
