using Dumbo.Api.DTOs.Clientes;

namespace Dumbo.Api.Interfaces;

public interface IRegistroService
{
    /// <summary>Registra un cliente. Devuelve null si el correo ya existe.</summary>
    ClienteResponseDto? RegistrarCliente(RegistrarClienteDto request);
    List<ClienteResponseDto> ListarClientes();
}
