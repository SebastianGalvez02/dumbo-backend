using Dumbo.Api.Interfaces;

namespace Dumbo.Api.Repositories;

public class CarritoRepository : ICarritoRepository
{
    private readonly Dictionary<int, Dictionary<string, int>> _carritos = new();
    private readonly object _candado = new();

    public Dictionary<string, int> Obtener(int clienteId)
    {
        lock (_candado)
        {
            return _carritos.TryGetValue(clienteId, out var carrito)
                ? new Dictionary<string, int>(carrito, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public bool Agregar(int clienteId, string codigo, int cantidad, int stock)
    {
        lock (_candado)
        {
            _carritos.TryGetValue(clienteId, out var carrito);
            var actual = carrito?.GetValueOrDefault(codigo) ?? 0;
            if (cantidad <= 0 || (long)actual + cantidad > stock)
                return false;

            if (carrito is null)
            {
                carrito = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                _carritos.Add(clienteId, carrito);
            }

            carrito[codigo] = actual + cantidad;
            return true;
        }
    }
}
