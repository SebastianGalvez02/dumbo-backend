using Dumbo.Api.DTOs.Clientes;
using Dumbo.Api.Interfaces;

namespace Dumbo.Api.Services;

public class ClienteService(IUsuarioRepository usuarios) : IClienteService
{
    public List<ClienteResponseDto> Listar() => usuarios.ListarClientes()
        .Select(u => new ClienteResponseDto(u.Id, u.Nombres, u.Apellidos, u.Telefono, u.Correo, u.Habilitado))
        .ToList();

    public ResultadoGestion Editar(int id, EditarClienteDto request, bool puedeCambiarCorreo) =>
        usuarios.EditarCliente(id, request.Nombres.Trim(), request.Apellidos.Trim(),
            request.Telefono.Trim(), request.Correo.Trim(), puedeCambiarCorreo);

    public ResultadoGestion CambiarEstado(int id, bool habilitado) => usuarios.CambiarEstadoCliente(id, habilitado);
}
