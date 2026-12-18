
namespace Dumbo.Api.DTOs.Pedidos;

public sealed record CrearPedidoDto(Guid ClaveCompra);

public sealed record DetallePedidoDto(string Codigo, string Nombre, int Cantidad, decimal PrecioUnitario, string? Imagen);

public sealed record PagoPedidoDto(long Id, string Estado, string? OrdenMercadoPagoId, string? CheckoutUrl);

public sealed record PedidoDto(
    long Id, string Estado, decimal Total, string Moneda, IReadOnlyList<DetallePedidoDto> Detalles, PagoPedidoDto? Pago,
    DateTime CreadoEn);
