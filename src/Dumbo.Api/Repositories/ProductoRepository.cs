using System.Collections.Concurrent;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;

namespace Dumbo.Api.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly ConcurrentDictionary<string, Producto> _productos = new(StringComparer.OrdinalIgnoreCase);

    public bool Crear(Producto producto)
    {
        return _productos.TryAdd(producto.Codigo.Trim(), producto);
    }
}
