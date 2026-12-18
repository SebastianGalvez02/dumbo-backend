using Dumbo.Api.DTOs.Reportes;

namespace Dumbo.Api.Interfaces;

public interface IReporteRepository
{
    List<VentaDiariaDto> Ventas(FiltroVentasDto filtro);
    List<ProductoVendidoDto> ProductosMasVendidos(FiltroVentasDto filtro);
    List<InventarioCategoriaDto> Inventario();
}
