using Dumbo.Api.DTOs.Carrito;

namespace Dumbo.Api.Interfaces;

public interface ICarritoService
{
    List<ItemCarritoResponseDto> Obtener(int clienteId);
    ResultadoAgregarCarrito Agregar(int clienteId, AgregarProductoCarritoDto request);
    bool Eliminar(int clienteId, string codigo, int? cantidad);
}

public enum ResultadoAgregarCarrito
{
    Exitoso,
    ProductoNoDisponible,
    StockInsuficiente,
    CantidadInvalida
}
