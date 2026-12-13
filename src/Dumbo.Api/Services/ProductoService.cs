using Dumbo.Api.DTOs.Productos;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;

namespace Dumbo.Api.Services;

public class ProductoService : IProductoService
{
    private readonly IProductoRepository _productos;

    public ProductoService(IProductoRepository productos)
    {
        _productos = productos;
    }

    public ProductoResponseDto? Crear(CrearProductoDto request)
    {
        var producto = new Producto
        {
            Codigo = request.Codigo.Trim(),
            Nombre = request.Nombre.Trim(),
            Categoria = request.Categoria.Trim(),
            Descripcion = request.Descripcion?.Trim(),
            Marca = request.Marca?.Trim(),
            Imagen = request.Imagen?.Trim(),
            Precio = request.Precio!.Value,
            Stock = request.Stock!.Value
        };

        if (!_productos.Crear(producto))
        {
            return null;
        }

        return ComoRespuesta(producto);
    }

    public List<ProductoResponseDto> Listar() => _productos.Listar().Select(ComoRespuesta).ToList();

    private static ProductoResponseDto ComoRespuesta(Producto producto) => new()
        {
            Codigo = producto.Codigo,
            Nombre = producto.Nombre,
            Categoria = producto.Categoria,
            Descripcion = producto.Descripcion,
            Marca = producto.Marca,
            Imagen = producto.Imagen,
            Precio = producto.Precio,
            Stock = producto.Stock
        };
}
