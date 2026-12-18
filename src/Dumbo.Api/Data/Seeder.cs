using Dumbo.Api.Models;
using Dumbo.Api.Repositories;
using MySqlConnector;

namespace Dumbo.Api.Data;

internal sealed class Seeder(MySqlConnection conexion, MySqlTransaction transaccion)
{
    private const string Version = "general-v1";

    public static bool Aplicar(MySqlDataSource origen)
    {
        using var conexion = origen.OpenConnection();
        using var bloqueo = conexion.CreateCommand();
        bloqueo.CommandText = "SELECT GET_LOCK(CONCAT('dumbo:', LEFT(SHA2(DATABASE(), 256), 48)), 30)";
        if (Convert.ToInt32(bloqueo.ExecuteScalar()) != 1)
            throw new InvalidOperationException("No se pudo obtener el bloqueo para ejecutar el seeder.");

        try
        {
            using var transaccion = conexion.BeginTransaction();
            var seeder = new Seeder(conexion, transaccion);
            if (Convert.ToInt64(seeder.Escalar(
                    "SELECT COUNT(*) FROM seed_ejecuciones WHERE version = @version", ("@version", Version))) > 0)
                return false;

            seeder.Cargar();
            seeder.Ejecutar("INSERT INTO seed_ejecuciones (version) VALUES (@version)", ("@version", Version));
            transaccion.Commit();
            return true;
        }
        finally
        {
            bloqueo.CommandText = "SELECT RELEASE_LOCK(CONCAT('dumbo:', LEFT(SHA2(DATABASE(), 256), 48)))";
            bloqueo.ExecuteScalar();
        }
    }

    private void Cargar()
    {
        var hoy = DateTime.UtcNow.Date;
        var clientes = InsertarUsuarios(hoy.AddDays(-100));
        var productos = InsertarProductos();

        for (var i = 0; i < clientes.Count; i++)
        {
            var carrito = Insertar("INSERT INTO carritos (usuario_id) VALUES (@cliente)", ("@cliente", clientes[i]));
            if (i < 4)
            {
                InsertarItem(carrito, productos[i], 2);
                InsertarItem(carrito, productos[i + 7], 1);
            }
        }

        for (var i = 0; i < 60; i++)
        {
            var estado = i < 50 ? "Pagado" : i < 55 ? "Pendiente" : "Cancelado";
            var creado = i < 50
                ? hoy.AddDays(-89 + i * 88 / 49).AddHours(10 + i % 8)
                : hoy.AddDays(i < 55 ? -1 : -(i - 53)).AddHours(8 + i % 5);
            var detalles = new[]
            {
                (Producto: productos[i % 30], Cantidad: 1 + i % 4),
                (Producto: productos[(i + 11) % 30], Cantidad: 1 + i % 3)
            };
            InsertarPedido(i + 1, clientes[i % clientes.Count], estado, creado, detalles);
        }

        var articulo = Insertar("""
            INSERT INTO articulos_reporte (nombre, categoria)
            VALUES (@nombre, @categoria)
            """, ("@nombre", "Detergente ropa 1 kg"), ("@categoria", "Limpieza"));
        foreach (var producto in productos.Where(p => p.Codigo is "DEMO-022" or "DEMO-023"))
            Ejecutar("""
                INSERT INTO equivalencias_producto (producto_id, articulo_id)
                VALUES (@producto, @articulo)
                """, ("@producto", producto.Id), ("@articulo", articulo));
    }

    private List<int> InsertarUsuarios(DateTime fecha)
    {
        var clientes = new List<int>();
        foreach (var usuario in DatosPrueba.ObtenerUsuarios(fecha))
        {
            var rolExistente = Escalar("SELECT rol FROM usuarios WHERE correo = @correo FOR UPDATE",
                ("@correo", usuario.Correo));
            if (rolExistente is not null)
            {
                if (usuario.Correo is not ("admin@dumbo.test" or "trabajador@dumbo.test" or "cliente@dumbo.test"
                    or "deshabilitado@dumbo.test" or "nuevo@dumbo.test") ||
                    (string)rolExistente != usuario.Rol.ToString())
                    throw new InvalidOperationException($"El correo de prueba {usuario.Correo} ya está ocupado.");

                continue;
            }

            UsuarioRepository.Insertar(conexion, usuario, transaccion);
            if (usuario.Rol == Rol.Cliente && usuario.Habilitado && !usuario.DebeCambiarContrasena)
                clientes.Add(usuario.Id);
        }

        return clientes;
    }

    private List<Producto> InsertarProductos()
    {
        var productos = DatosPrueba.ObtenerProductos();
        foreach (var producto in productos)
        {
            producto.Id = checked((int)Insertar("""
                INSERT INTO productos (codigo, nombre, categoria, marca, precio, stock)
                VALUES (@codigo, @nombre, @categoria, @marca, @precio, @stock)
                """, ("@codigo", producto.Codigo), ("@nombre", producto.Nombre), ("@categoria", producto.Categoria),
                ("@marca", producto.Marca!), ("@precio", producto.Precio), ("@stock", producto.Stock)));
        }

        return productos;
    }

    private void InsertarItem(long carrito, Producto producto, int cantidad)
        => Ejecutar("""
            INSERT INTO items_carrito (carrito_id, producto_id, cantidad)
            VALUES (@carrito, @producto, @cantidad)
            """, ("@carrito", carrito), ("@producto", producto.Id), ("@cantidad", cantidad));

    private void InsertarPedido(int numero, int cliente, string estado, DateTime creado,
        (Producto Producto, int Cantidad)[] detalles)
    {
        var total = detalles.Sum(d => d.Producto.Precio * d.Cantidad);
        var resuelto = creado.AddMinutes(3);
        var pedido = Insertar("""
            INSERT INTO pedidos (usuario_id, clave_compra, estado, creado_en, confirmado_en, total, moneda)
            VALUES (@cliente, @clave, @estado, @creado, @confirmado, @total, 'CLP')
            """, ("@cliente", cliente), ("@clave", $"00000000-0000-4000-8000-{numero:000000000000}"),
            ("@estado", estado), ("@creado", creado),
            ("@confirmado", estado == "Pagado" ? resuelto : DBNull.Value), ("@total", total));

        foreach (var (producto, cantidad) in detalles)
        {
            Ejecutar("""
                INSERT INTO detalles_pedido (pedido_id, producto_id, cantidad, precio_unitario)
                VALUES (@pedido, @producto, @cantidad, @precio)
                """, ("@pedido", pedido), ("@producto", producto.Id), ("@cantidad", cantidad), ("@precio", producto.Precio));

            if (estado != "Cancelado" && Ejecutar("""
                    UPDATE productos SET stock = stock - @cantidad WHERE id = @producto AND stock >= @cantidad
                    """, ("@cantidad", cantidad), ("@producto", producto.Id)) != 1)
                throw new InvalidOperationException($"Stock insuficiente para el producto de prueba {producto.Codigo}.");
        }

        if (estado == "Pendiente" && numero <= 53)
            return;

        Ejecutar("""
            INSERT INTO pagos (pedido_id, proveedor, referencia, importe, moneda, estado, creado_en, resuelto_en)
            VALUES (@pedido, 'Seeder', @referencia, @total, 'CLP', @estado, @creado, @resuelto)
            """, ("@pedido", pedido), ("@referencia", $"DEMO-{numero:000}"), ("@total", total),
            ("@estado", estado == "Pagado" ? "Aprobado" : "Rechazado"),
            ("@creado", creado.AddMinutes(1)), ("@resuelto", resuelto));
    }

    private MySqlCommand CrearComando(string sql, params (string Nombre, object Valor)[] parametros)
    {
        var comando = new MySqlCommand(sql, conexion, transaccion);
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor);
        return comando;
    }

    private object? Escalar(string sql, params (string Nombre, object Valor)[] parametros)
    {
        using var comando = CrearComando(sql, parametros);
        return comando.ExecuteScalar();
    }

    private int Ejecutar(string sql, params (string Nombre, object Valor)[] parametros)
    {
        using var comando = CrearComando(sql, parametros);
        return comando.ExecuteNonQuery();
    }

    private long Insertar(string sql, params (string Nombre, object Valor)[] parametros)
    {
        using var comando = CrearComando(sql, parametros);
        comando.ExecuteNonQuery();
        return comando.LastInsertedId;
    }
}
