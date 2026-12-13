namespace Dumbo.Api.Models;

/// <summary>
/// Usuario del sistema. Clientes, trabajadores y administradores comparten
/// esta entidad y se diferencian por su Rol.
/// </summary>
public class Usuario
{
    public int Id { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;

    /// <summary>Correo de inicio de sesión. Debe ser único.</summary>
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña hasheada.</summary>
    public string ContrasenaHash { get; set; } = string.Empty;

    public Rol Rol { get; set; }

    /// <summary>Un usuario deshabilitado no puede iniciar sesión.</summary>
    public bool Habilitado { get; set; } = true;

    /// <summary>Debe cambiar su contraseña inicial al iniciar sesión..</summary>
    public bool DebeCambiarContrasena { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public string? TokenRecuperacionHash { get; set; }

    public DateTime? TokenRecuperacionExpira { get; set; }
}
