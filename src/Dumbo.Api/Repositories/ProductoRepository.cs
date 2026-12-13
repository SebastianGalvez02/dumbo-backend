using System.Collections.Concurrent;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;

namespace Dumbo.Api.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly ConcurrentDictionary<string, Producto> _productos = new(StringComparer.OrdinalIgnoreCase);

    public List<Producto> Listar() => _productos.Values.OrderBy(p => p.Codigo).ToList();

    public Producto? ObtenerPorCodigo(string codigo) =>
        _productos.TryGetValue(codigo.Trim(), out var producto) ? producto : null;

    public bool Crear(Producto producto)
    {
        return _productos.TryAdd(producto.Codigo.Trim(), producto);
    }
}
