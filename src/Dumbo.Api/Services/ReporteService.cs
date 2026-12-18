using Dumbo.Api.DTOs.Reportes;
using Dumbo.Api.Interfaces;

namespace Dumbo.Api.Services;

public class ReporteService(IReporteRepository reportes) : IReporteService
{
    public List<VentaDiariaDto> Ventas(FiltroVentasDto filtro) => reportes.Ventas(filtro);
    public List<ProductoVendidoDto> ProductosMasVendidos(FiltroVentasDto filtro) => reportes.ProductosMasVendidos(filtro);
    public List<InventarioCategoriaDto> Inventario() => reportes.Inventario();
}
