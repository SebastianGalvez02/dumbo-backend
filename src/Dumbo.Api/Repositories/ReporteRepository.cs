using Dumbo.Api.DTOs.Reportes;
using Dumbo.Api.Interfaces;
using MySqlConnector;

namespace Dumbo.Api.Repositories;

public class ReporteRepository(Func<MySqlDataSource> origen) : IReporteRepository
{
    public List<VentaDiariaDto> Ventas(FiltroVentasDto filtro)
    {
        using var conexion = origen().OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandTimeout = 15;
        comando.CommandText = """
            SELECT fecha_utc, moneda, pedidos, importe FROM reporte_ventas_diarias
            WHERE fecha_utc BETWEEN @desde AND @hasta
            ORDER BY fecha_utc, moneda
            """;
        AgregarFechas(comando, filtro);
        using var lector = comando.ExecuteReader();
        var filas = new List<VentaDiariaDto>();
        while (lector.Read())
            filas.Add(new VentaDiariaDto(DateOnly.FromDateTime(lector.GetDateTime("fecha_utc")),
                lector.GetString("moneda"), lector.GetInt64("pedidos"), lector.GetDecimal("importe")));
        return filas;
    }

    public List<ProductoVendidoDto> ProductosMasVendidos(FiltroVentasDto filtro)
    {
        using var conexion = origen().OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandTimeout = 15;
        comando.CommandText = """
            SELECT clave_articulo, MIN(nombre) AS nombre, moneda, SUM(unidades) AS unidades, SUM(importe) AS importe
            FROM reporte_ventas_productos WHERE fecha_utc BETWEEN @desde AND @hasta
            GROUP BY clave_articulo, moneda ORDER BY unidades DESC, clave_articulo, moneda LIMIT 10
            """;
        AgregarFechas(comando, filtro);
        using var lector = comando.ExecuteReader();
        var filas = new List<ProductoVendidoDto>();
        while (lector.Read())
            filas.Add(new ProductoVendidoDto(lector.GetString("clave_articulo"), lector.GetString("nombre"),
                lector.GetString("moneda"), lector.GetInt64("unidades"), lector.GetDecimal("importe")));
        return filas;
    }

    public List<InventarioCategoriaDto> Inventario()
    {
        using var conexion = origen().OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandTimeout = 15;
        comando.CommandText = "SELECT categoria, articulos, stock_disponible FROM reporte_inventario ORDER BY categoria";
        using var lector = comando.ExecuteReader();
        var filas = new List<InventarioCategoriaDto>();
        while (lector.Read())
            filas.Add(new InventarioCategoriaDto(lector.GetString("categoria"),
                lector.GetInt64("articulos"), lector.GetInt64("stock_disponible")));
        return filas;
    }

    private static void AgregarFechas(MySqlCommand comando, FiltroVentasDto filtro)
    {
        comando.Parameters.AddWithValue("@desde", filtro.Desde.ToDateTime(TimeOnly.MinValue));
        comando.Parameters.AddWithValue("@hasta", filtro.Hasta.ToDateTime(TimeOnly.MinValue));
    }
}
