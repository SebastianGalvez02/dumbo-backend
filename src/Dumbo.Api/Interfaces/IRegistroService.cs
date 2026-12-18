using Dumbo.Api.DTOs.Clientes;

namespace Dumbo.Api.Interfaces;

public interface IRegistroService
{
    /// <summary>Registra un cliente. Devuelve null si el correo ya existe.</summary>
    RegistroClienteResultado? RegistrarCliente(RegistrarClienteDto request);
    List<ClienteResponseDto> ListarClientes();
}

public record RegistroClienteResultado(ClienteResponseDto Cliente, bool CorreoEnviado)
{
    public string Mensaje => CorreoEnviado
        ? "Registro exitoso. Revisa tu correo para obtener tu contraseña inicial"
        : "La cuenta fue creada, pero no se pudo enviar el correo. Usa la recuperación de contraseña para acceder.";
}
