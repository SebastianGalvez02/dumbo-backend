namespace Dumbo.Api.DTOs.Productos;

public record ErrorFilaProductoDto(int Fila, List<string> Motivos);

public record ResultadoImportacionDto(int Registrados, List<ErrorFilaProductoDto> Errores)
{
    public int Rechazados => Errores.Count;
}
