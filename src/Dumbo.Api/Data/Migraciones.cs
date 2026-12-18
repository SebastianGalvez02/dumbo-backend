using Dumbo.Api.Repositories;
using MySqlConnector;

namespace Dumbo.Api.Data;

internal static class Migraciones
{
    private static readonly string[] OrdenDeAplicacion =
    [
        "usuarios", "productos", "carritos", "items_carrito", "pedidos", "detalles_pedido",
        "pagos", "articulos_reporte", "equivalencias_producto", "agregar_al_carrito",
        "preparar_pedido", "registrar_pago", "resolver_pago", "cancelar_pedido",
        "reporte_catalogo", "reporte_ventas_diarias", "reporte_ventas_productos", "reporte_inventario",
        "reporte_catalogo_normalizado", "ordenes_mercado_pago", "reporte_catalogo_calidad_datos"
    ];

    public static void Aplicar(MySqlDataSource origen, bool desarrollo)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT GET_LOCK(CONCAT('dumbo:', LEFT(SHA2(DATABASE(), 256), 48)), 30)";
        if (Convert.ToInt32(comando.ExecuteScalar()) != 1)
            throw new InvalidOperationException("No se pudo obtener el bloqueo para migrar la base.");

        try
        {
            comando.CommandText = """
                CREATE TABLE IF NOT EXISTS migraciones (
                    version VARCHAR(150) PRIMARY KEY,
                    aplicada_en TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
                ) ENGINE=InnoDB
                """;
            comando.ExecuteNonQuery();

            var ensamblado = typeof(Migraciones).Assembly;
            const string prefijo = "Migraciones/";
            var recursos = ensamblado.GetManifestResourceNames()
                .Where(nombre => nombre.StartsWith(prefijo, StringComparison.Ordinal))
                .ToHashSet(StringComparer.Ordinal);
            if (!recursos.SetEquals(OrdenDeAplicacion.Select(nombre => $"{prefijo}{nombre}.sql")))
                throw new InvalidOperationException("Los scripts SQL y el orden de migraciones no coinciden.");

            foreach (var nombre in OrdenDeAplicacion)
            {
                var version = nombre + ".sql";
                var recurso = prefijo + version;
                comando.Parameters.Clear();
                comando.Parameters.AddWithValue("@version", version);
                comando.CommandText = "SELECT COUNT(*) FROM migraciones WHERE version = @version";
                if (Convert.ToInt32(comando.ExecuteScalar()) != 0) continue;

                // Conservar la fecha original al adoptar el nombre de un script ya aplicado.
                comando.CommandText = """
                    UPDATE migraciones SET version = @version
                    WHERE version REGEXP '^[0-9]{3}_' AND SUBSTRING(version, 5) = @version
                    """;
                if (comando.ExecuteNonQuery() == 1) continue;

                using var lector = new StreamReader(ensamblado.GetManifestResourceStream(recurso)!);
                comando.CommandText = lector.ReadToEnd();
                try
                {
                    comando.ExecuteNonQuery();
                }
                catch (MySqlException ex) when (ex.Number is 1050 or 1304)
                {
                    // MySQL confirma el DDL antes de registrar la versión. Solo se admite
                    // un objeto preexistente si lleva la marca actual o anterior de esta migración.
                    comando.Parameters.AddWithValue("@nombre", nombre);
                    comando.CommandText = ex.Number == 1050 ? """
                        SELECT COUNT(*) FROM information_schema.tables
                        WHERE table_schema = DATABASE() AND table_name = @nombre
                          AND REGEXP_REPLACE(table_comment, '^dumbo/[0-9]{3}_', 'dumbo/') = CONCAT('dumbo/', @version)
                        """ : """
                        SELECT COUNT(*) FROM information_schema.routines
                        WHERE routine_schema = DATABASE() AND routine_type = 'PROCEDURE'
                          AND routine_name = @nombre
                          AND REGEXP_REPLACE(routine_comment, '^dumbo/[0-9]{3}_', 'dumbo/') = CONCAT('dumbo/', @version)
                        """;
                    if (Convert.ToInt32(comando.ExecuteScalar()) != 1)
                        throw new InvalidOperationException($"Hay un objeto previo incompatible con {recurso}.", ex);
                }
                comando.CommandText = "INSERT INTO migraciones (version) VALUES (@version)";
                comando.ExecuteNonQuery();
            }

            if (desarrollo)
            {
                comando.CommandText = "SELECT COUNT(*) FROM usuarios";
                if (Convert.ToInt64(comando.ExecuteScalar()) == 0)
                {
                    using var transaccion = conexion.BeginTransaction();
                    foreach (var usuario in DatosPrueba.ObtenerUsuarios())
                        UsuarioRepository.Insertar(conexion, usuario, transaccion);
                    transaccion.Commit();
                }
            }
        }
        finally
        {
            comando.CommandText = "SELECT RELEASE_LOCK(CONCAT('dumbo:', LEFT(SHA2(DATABASE(), 256), 48)))";
            comando.ExecuteScalar();
        }
    }
}
