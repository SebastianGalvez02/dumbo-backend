
using Dumbo.Api.DTOs.Pedidos;
using MySqlConnector;

namespace Dumbo.Api.Repositories;

public sealed class PedidoRepository(MySqlDataSource origen)
{
    internal const string Proveedor = "MercadoPago";

    public async Task<long> PrepararAsync(int clienteId, Guid claveCompra, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "CALL preparar_pedido(@cliente, @clave)";
        comando.Parameters.AddWithValue("@cliente", clienteId);
        comando.Parameters.AddWithValue("@clave", claveCompra.ToString("D"));
        return Convert.ToInt64(await comando.ExecuteScalarAsync(ct));
    }

    public async Task<PedidoDto?> ObtenerAsync(int clienteId, long pedidoId, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT pe.estado, pe.total, pe.moneda, pe.creado_en, p.codigo, p.nombre, p.imagen, d.cantidad, d.precio_unitario,
                   pa.id AS pago_id, pa.estado AS estado_pago, mp.orden_id, mp.checkout_url
            FROM pedidos pe
            JOIN detalles_pedido d ON d.pedido_id = pe.id
            JOIN productos p ON p.id = d.producto_id
            LEFT JOIN pagos pa ON pa.id = (SELECT id FROM pagos WHERE pedido_id = pe.id ORDER BY id DESC LIMIT 1)
            LEFT JOIN ordenes_mercado_pago mp ON mp.pago_id = pa.id
            WHERE pe.id = @pedido AND pe.usuario_id = @cliente
            ORDER BY d.producto_id
            """;
        comando.Parameters.AddWithValue("@pedido", pedidoId);
        comando.Parameters.AddWithValue("@cliente", clienteId);

        await using var lector = await comando.ExecuteReaderAsync(ct);
        if (!await lector.ReadAsync(ct))
            return null;

        var detalles = new List<DetallePedidoDto>();
        PagoPedidoDto? pago = null;
        if (!lector.IsDBNull(lector.GetOrdinal("pago_id")))
        {
            var estado = lector.GetString("estado_pago");
            pago = new PagoPedidoDto(lector.GetInt64("pago_id"), estado, TextoOpcional(lector, "orden_id"),
                estado == "Pendiente" ? TextoOpcional(lector, "checkout_url") : null);
        }
        var pedido = new PedidoDto(pedidoId, lector.GetString("estado"), lector.GetDecimal("total"),
            lector.GetString("moneda"), detalles, pago,
            DateTime.SpecifyKind(lector.GetDateTime("creado_en"), DateTimeKind.Utc));
        do
        {
            detalles.Add(new DetallePedidoDto(lector.GetString("codigo"), lector.GetString("nombre"),
                lector.GetInt32("cantidad"), lector.GetDecimal("precio_unitario"), TextoOpcional(lector, "imagen")));
        } while (await lector.ReadAsync(ct));

        return pedido;
    }

    public async Task<List<PedidoDto>> ListarAsync(int clienteId, CancellationToken ct)
    {
        var ids = new List<long>();
        await using (var conexion = await origen.OpenConnectionAsync(ct))
        await using (var comando = conexion.CreateCommand())
        {
            comando.CommandText = "SELECT id FROM pedidos WHERE usuario_id = @cliente ORDER BY id DESC LIMIT 50";
            comando.Parameters.AddWithValue("@cliente", clienteId);
            await using var lector = await comando.ExecuteReaderAsync(ct);
            while (await lector.ReadAsync(ct))
                ids.Add(lector.GetInt64("id"));
        }

        // Se reutiliza ObtenerAsync para que cada pedido venga con sus productos y su último pago.
        var resultado = new List<PedidoDto>();
        foreach (var id in ids)
        {
            if (await ObtenerAsync(clienteId, id, ct) is { } pedido)
                resultado.Add(pedido);
        }
        return resultado;
    }

    internal async Task<IntentoMercadoPago?> ObtenerOCrearIntentoAsync(
        int clienteId, PedidoDto pedido, string referencia, string solicitud, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var tx = await conexion.BeginTransactionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.Transaction = tx;
        comando.CommandText = "SELECT estado FROM pedidos WHERE id = @pedido AND usuario_id = @cliente FOR UPDATE";
        comando.Parameters.AddWithValue("@pedido", pedido.Id);
        comando.Parameters.AddWithValue("@cliente", clienteId);
        if ((string?)await comando.ExecuteScalarAsync(ct) != "Pendiente")
            return null;

        // El bloqueo del pedido serializa la creación con los procedimientos de pago y cancelación.
        comando.CommandText = """
            SELECT pa.id AS pago_id, pa.pedido_id, pa.referencia, pa.importe, pa.moneda, pa.estado,
                   mp.solicitud, mp.orden_id, mp.checkout_url
            FROM pagos pa LEFT JOIN ordenes_mercado_pago mp ON mp.pago_id = pa.id
            WHERE pa.pedido_activo = @pedido
            """;
        await using (var lector = await comando.ExecuteReaderAsync(ct))
        {
            if (await lector.ReadAsync(ct))
                return lector.IsDBNull(lector.GetOrdinal("solicitud")) ? null : LeerIntento(lector);
        }

        comando.CommandText = """
            INSERT INTO pagos (pedido_id, proveedor, referencia, importe, moneda)
            SELECT id, @proveedor, @referencia, total, moneda FROM pedidos WHERE id = @pedido
            """;
        comando.Parameters.AddWithValue("@proveedor", Proveedor);
        comando.Parameters.AddWithValue("@referencia", referencia);
        await comando.ExecuteNonQueryAsync(ct);

        var pagoId = comando.LastInsertedId;
        comando.CommandText = "INSERT INTO ordenes_mercado_pago (pago_id, solicitud) VALUES (@pago, @solicitud)";
        comando.Parameters.AddWithValue("@pago", pagoId);
        comando.Parameters.AddWithValue("@solicitud", solicitud);
        await comando.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return new IntentoMercadoPago(pagoId, pedido.Id, referencia, pedido.Total, pedido.Moneda,
            "Pendiente", solicitud, null, null);
    }

    internal async Task<IntentoMercadoPago?> ObtenerIntentoAsync(string referencia, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT pa.id AS pago_id, pa.pedido_id, pa.referencia, pa.importe, pa.moneda, pa.estado,
                   mp.solicitud, mp.orden_id, mp.checkout_url
            FROM pagos pa JOIN ordenes_mercado_pago mp ON mp.pago_id = pa.id
            WHERE pa.proveedor = @proveedor AND pa.referencia = @referencia
            """;
        comando.Parameters.AddWithValue("@proveedor", Proveedor);
        comando.Parameters.AddWithValue("@referencia", referencia);
        await using var lector = await comando.ExecuteReaderAsync(ct);
        return await lector.ReadAsync(ct) ? LeerIntento(lector) : null;
    }

    internal async Task<bool> VincularOrdenAsync(long pagoId, string ordenId, string? checkoutUrl, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = """
            UPDATE ordenes_mercado_pago SET orden_id = @orden, checkout_url = COALESCE(checkout_url, @url)
            WHERE pago_id = @pago AND (orden_id IS NULL OR orden_id = @orden)
            """;
        comando.Parameters.AddWithValue("@pago", pagoId);
        comando.Parameters.AddWithValue("@orden", ordenId);
        comando.Parameters.AddWithValue("@url", checkoutUrl);
        try
        {
            return await comando.ExecuteNonQueryAsync(ct) == 1;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return false;
        }
    }

    internal async Task ResolverPagoAsync(IntentoMercadoPago intento, string resultado, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "CALL resolver_pago(@pedido, @proveedor, @referencia, @resultado, @importe, @moneda)";
        comando.Parameters.AddWithValue("@pedido", intento.PedidoId);
        comando.Parameters.AddWithValue("@proveedor", Proveedor);
        comando.Parameters.AddWithValue("@referencia", intento.Referencia);
        comando.Parameters.AddWithValue("@resultado", resultado);
        comando.Parameters.AddWithValue("@importe", intento.Importe);
        comando.Parameters.AddWithValue("@moneda", intento.Moneda);
        await comando.ExecuteNonQueryAsync(ct);
    }

    public async Task CancelarAsync(long pedidoId, CancellationToken ct)
    {
        await using var conexion = await origen.OpenConnectionAsync(ct);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "CALL cancelar_pedido(@pedido)";
        comando.Parameters.AddWithValue("@pedido", pedidoId);
        await comando.ExecuteNonQueryAsync(ct);
    }

    private static IntentoMercadoPago LeerIntento(MySqlDataReader lector) => new(
        lector.GetInt64("pago_id"), lector.GetInt64("pedido_id"), lector.GetString("referencia"),
        lector.GetDecimal("importe"), lector.GetString("moneda"), lector.GetString("estado"),
        lector.GetString("solicitud"), TextoOpcional(lector, "orden_id"), TextoOpcional(lector, "checkout_url"));

    private static string? TextoOpcional(MySqlDataReader lector, string columna) =>
        lector.IsDBNull(lector.GetOrdinal(columna)) ? null : lector.GetString(columna);
}

internal sealed record IntentoMercadoPago(long Id, long PedidoId, string Referencia, decimal Importe,
    string Moneda, string Estado, string Solicitud, string? OrdenId, string? CheckoutUrl);
