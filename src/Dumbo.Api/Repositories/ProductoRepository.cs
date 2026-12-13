using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using MySqlConnector;

namespace Dumbo.Api.Repositories;

public class ProductoRepository(MySqlDataSource origen) : IProductoRepository
{
    public bool Crear(Producto producto)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            INSERT INTO productos (codigo, nombre, categoria, descripcion, marca, imagen, precio, stock)
            VALUES (@codigo, @nombre, @categoria, @descripcion, @marca, @imagen, @precio, @stock)
            """;
        comando.Parameters.AddWithValue("@codigo", producto.Codigo);
        comando.Parameters.AddWithValue("@nombre", producto.Nombre);
        comando.Parameters.AddWithValue("@categoria", producto.Categoria);
        comando.Parameters.AddWithValue("@descripcion", producto.Descripcion);
        comando.Parameters.AddWithValue("@marca", producto.Marca);
        comando.Parameters.AddWithValue("@imagen", producto.Imagen);
        comando.Parameters.AddWithValue("@precio", producto.Precio);
        comando.Parameters.AddWithValue("@stock", producto.Stock);
        try
        {
            comando.ExecuteNonQuery();
            producto.Id = checked((int)comando.LastInsertedId);
            return true;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return false;
        }
    }

    public Producto? ObtenerPorCodigo(string codigo)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT id, codigo, nombre, categoria, descripcion, marca, imagen, precio, stock
            FROM productos WHERE codigo = @codigo
            """;
        comando.Parameters.AddWithValue("@codigo", codigo.Trim());
        using var lector = comando.ExecuteReader();
        if (!lector.Read())
            return null;

        return new Producto
        {
            Id = lector.GetInt32("id"),
            Codigo = lector.GetString("codigo"),
            Nombre = lector.GetString("nombre"),
            Categoria = lector.GetString("categoria"),
            Descripcion = lector.IsDBNull(4) ? null : lector.GetString(4),
            Marca = lector.IsDBNull(5) ? null : lector.GetString(5),
            Imagen = lector.IsDBNull(6) ? null : lector.GetString(6),
            Precio = lector.GetDecimal("precio"),
            Stock = lector.GetInt32("stock")
        };
    }

    public List<Producto> Listar()
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT id, codigo, nombre, categoria, descripcion, marca, imagen, precio, stock
            FROM productos ORDER BY id
            """;
        using var lector = comando.ExecuteReader();
        var productos = new List<Producto>();
        while (lector.Read())
        {
            productos.Add(new Producto
            {
                Id = lector.GetInt32("id"),
                Codigo = lector.GetString("codigo"),
                Nombre = lector.GetString("nombre"),
                Categoria = lector.GetString("categoria"),
                Descripcion = lector.IsDBNull(4) ? null : lector.GetString(4),
                Marca = lector.IsDBNull(5) ? null : lector.GetString(5),
                Imagen = lector.IsDBNull(6) ? null : lector.GetString(6),
                Precio = lector.GetDecimal("precio"),
                Stock = lector.GetInt32("stock")
            });
        }
        return productos;
    }
}
