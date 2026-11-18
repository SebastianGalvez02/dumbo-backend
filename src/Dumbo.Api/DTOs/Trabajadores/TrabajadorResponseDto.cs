namespace Dumbo.Api.DTOs.Trabajadores;

public record TrabajadorResponseDto(int Id, string Nombres, string Apellidos,
    string Telefono, string Correo, bool Habilitado);
