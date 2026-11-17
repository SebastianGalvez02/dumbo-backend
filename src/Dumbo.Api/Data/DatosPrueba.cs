using Dumbo.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Dumbo.Api.Data;

/// <summary>
/// Datos de prueba.
///  - admin@dumbo.test         / Admin1234      (Administrador)
///  - trabajador@dumbo.test    / Trabajador123  (Trabajador)
///  - cliente@dumbo.test       / Cliente123     (Cliente)
///  - deshabilitado@dumbo.test / Cliente123     (Cliente deshabilitado)
///  - nuevo@dumbo.test         / JuanPerez      (debe cambiar contraseña)
/// </summary>
public static class DatosPrueba
{
    private static readonly PasswordHasher<Usuario> Hasher = new();

    public static List<Usuario> ObtenerUsuarios()
    {
        return
        [
            Crear(1, "Ana", "Rojas", "+56911111111", "admin@dumbo.test", "Admin1234", Rol.Administrador),
            Crear(2, "Pedro", "Soto", "+56922222222", "trabajador@dumbo.test", "Trabajador123", Rol.Trabajador),
            Crear(3, "María", "González", "+56933333333", "cliente@dumbo.test", "Cliente123", Rol.Cliente),
            Crear(4, "Luis", "Muñoz", "+56944444444", "deshabilitado@dumbo.test", "Cliente123", Rol.Cliente,
                habilitado: false),
            Crear(5, "Juan", "Pérez", "+56955555555", "nuevo@dumbo.test", "JuanPerez", Rol.Cliente,
                debeCambiarContrasena: true),
        ];
    }

    private static Usuario Crear(int id, string nombres, string apellidos, string telefono,
        string correo, string contrasena, Rol rol,
        bool habilitado = true, bool debeCambiarContrasena = false)
    {
        var usuario = new Usuario
        {
            Id = id,
            Nombres = nombres,
            Apellidos = apellidos,
            Telefono = telefono,
            Correo = correo,
            Rol = rol,
            Habilitado = habilitado,
            DebeCambiarContrasena = debeCambiarContrasena,
        };
        usuario.ContrasenaHash = Hasher.HashPassword(usuario, contrasena);
        return usuario;
    }
}
