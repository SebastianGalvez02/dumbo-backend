using Dumbo.Api.DTOs.Trabajadores;

namespace Dumbo.Api.Interfaces;

public interface ITrabajadorService
{
    List<TrabajadorResponseDto> Listar();
    TrabajadorResponseDto? Crear(CrearTrabajadorDto request);
    ResultadoGestion Editar(int id, EditarTrabajadorDto request);
    ResultadoGestion CambiarEstado(int id, bool habilitado);
}
