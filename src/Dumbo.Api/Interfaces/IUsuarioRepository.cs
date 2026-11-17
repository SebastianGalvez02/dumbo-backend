using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorCorreo(string correo);
    Usuario? ObtenerPorId(int id);
    void Actualizar(Usuario usuario);
}
