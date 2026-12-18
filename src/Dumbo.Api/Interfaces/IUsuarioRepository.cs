using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorCorreo(string correo);
    Usuario? ObtenerPorId(int id);
    bool GuardarRecuperacion(Usuario usuario, string tokenHash, DateTime expira);
    bool CambiarContrasena(Usuario usuario, string nuevaHash, string? tokenHash = null);
    List<Usuario> ListarTrabajadores();
    bool CrearTrabajador(Usuario usuario);
    ResultadoGestion EditarTrabajador(int id, string nombres, string apellidos, string telefono, string correo);
    ResultadoGestion CambiarEstadoTrabajador(int id, bool habilitado);
    bool CrearCliente(Usuario usuario);
    List<Usuario> ListarClientes();
    ResultadoGestion EditarCliente(int id, string nombres, string apellidos, string telefono, string correo, bool puedeCambiarCorreo);
    ResultadoGestion CambiarEstadoCliente(int id, bool habilitado);
}

public enum ResultadoGestion
{
    Exitoso,
    NoEncontrado,
    CorreoDuplicado,
    CorreoNoPermitido
}
