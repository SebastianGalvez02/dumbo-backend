using Dumbo.Api.Interfaces;
using MySqlConnector;

namespace Dumbo.Api.Repositories;

public class CarritoRepository(MySqlDataSource origen) : ICarritoRepository
{
    public Dictionary<string, int> Obtener(int clienteId)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT p.codigo, i.cantidad
            FROM carritos c
            JOIN items_carrito i ON i.carrito_id = c.id
            JOIN productos p ON p.id = i.producto_id
            WHERE c.usuario_id = @cliente
            ORDER BY p.nombre
            """;
        comando.Parameters.AddWithValue("@cliente", clienteId);

        var carrito = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            carrito[lector.GetString("codigo")] = lector.GetInt32("cantidad");
        }
        return carrito;
    }

    public ResultadoAgregarCarrito Agregar(int clienteId, int productoId, int cantidad)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "CALL agregar_al_carrito(@cliente, @producto, @unidades)";
        comando.Parameters.AddWithValue("@cliente", clienteId);
        comando.Parameters.AddWithValue("@producto", productoId);
        comando.Parameters.AddWithValue("@unidades", cantidad);

        try
        {
            comando.ExecuteNonQuery();
            return ResultadoAgregarCarrito.Exitoso;
        }
        catch (MySqlException ex) when (ex.SqlState == "45000")
        {
            // El procedimiento informa sus validaciones con SIGNAL SQLSTATE '45000'
            if (ex.Message.Contains("supera el stock"))
                return ResultadoAgregarCarrito.StockInsuficiente;
            if (ex.Message.Contains("Producto no disponible"))
                return ResultadoAgregarCarrito.ProductoNoDisponible;
            return ResultadoAgregarCarrito.CantidadInvalida;
        }
    }
}