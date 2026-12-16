using Dumbo.Api.DTOs.Carrito;
using Dumbo.Api.DTOs.Productos;
using Dumbo.Api.Interfaces;

namespace Dumbo.Api.Services;

public class CarritoService(ICarritoRepository carritos, IProductoRepository productos) : ICarritoService
{
    public List<ItemCarritoResponseDto> Obtener(int clienteId)
    {
        var resultado = new List<ItemCarritoResponseDto>();
        foreach (var (codigo, cantidad) in carritos.Obtener(clienteId))
        {
            var producto = productos.ObtenerPorCodigo(codigo);
            if (producto is null)
                continue;

            resultado.Add(new ItemCarritoResponseDto(new ProductoResponseDto
            {
                Codigo = producto.Codigo,
                Nombre = producto.Nombre,
                Descripcion = producto.Descripcion,
                Categoria = producto.Categoria,
                Marca = producto.Marca,
                Imagen = producto.Imagen,
                Precio = producto.Precio,
                Stock = producto.Stock
            }, cantidad));
        }
        return resultado;
    }

    public ResultadoAgregarCarrito Agregar(int clienteId, AgregarProductoCarritoDto request)
    {
        if (request.Cantidad is null or <= 0)
            return ResultadoAgregarCarrito.CantidadInvalida;

        var producto = productos.ObtenerPorCodigo(request.Codigo);
        if (producto is null || producto.Stock <= 0)
            return ResultadoAgregarCarrito.ProductoNoDisponible;

        return carritos.Agregar(clienteId, producto.Id, request.Cantidad.Value);
    }
    public bool Eliminar(int clienteId, string codigo, int? cantidad) =>
        carritos.Eliminar(clienteId, codigo.Trim(), cantidad);
}
