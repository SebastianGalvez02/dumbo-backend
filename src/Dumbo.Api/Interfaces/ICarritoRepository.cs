namespace Dumbo.Api.Interfaces;

public interface ICarritoRepository
{
    Dictionary<string, int> Obtener(int clienteId);

    ResultadoAgregarCarrito Agregar(int clienteId, int productoId, int cantidad);
}