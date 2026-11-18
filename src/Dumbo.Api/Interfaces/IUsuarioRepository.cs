using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorCorreo(string correo);
    Usuario? ObtenerPorId(int id);
    void Actualizar(Usuario usuario);
    List<Usuario> ListarTrabajadores();
    bool CrearTrabajador(Usuario usuario);
    ResultadoGestion EditarTrabajador(int id, string nombres, string apellidos, string telefono, string correo);
    ResultadoGestion CambiarEstadoTrabajador(int id, bool habilitado);
}

public enum ResultadoGestion
{
    Exitoso,
    NoEncontrado,
    CorreoDuplicado
}
