using Dumbo.Api.DTOs.Clientes;

namespace Dumbo.Api.Interfaces;

public interface IClienteService
{
    List<ClienteResponseDto> Listar();
    ResultadoGestion Editar(int id, EditarClienteDto request, bool puedeCambiarCorreo);
    ResultadoGestion CambiarEstado(int id, bool habilitado);
}
