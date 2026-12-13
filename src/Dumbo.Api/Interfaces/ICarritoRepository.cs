namespace Dumbo.Api.Interfaces;

public interface ICarritoRepository
{
    Dictionary<string, int> Obtener(int clienteId);
    bool Agregar(int clienteId, string codigo, int cantidad, int stock);
}
