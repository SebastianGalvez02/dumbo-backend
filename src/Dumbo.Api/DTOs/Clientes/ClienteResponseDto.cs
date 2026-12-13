namespace Dumbo.Api.DTOs.Clientes;

public record ClienteResponseDto(int Id, string Nombres, string Apellidos,
    string Telefono, string Correo, bool Habilitado);
