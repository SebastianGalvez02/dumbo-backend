using Dumbo.Api.Data;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;

namespace Dumbo.Api.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly List<Usuario> _usuarios = DatosPrueba.ObtenerUsuarios();

    public Usuario? ObtenerPorCorreo(string correo)
    {
        return _usuarios.FirstOrDefault(u =>
            u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public Usuario? ObtenerPorId(int id)
    {
        return _usuarios.FirstOrDefault(u => u.Id == id);
    }

    public void Actualizar(Usuario usuario)
    {
        var indice = _usuarios.FindIndex(u => u.Id == usuario.Id);
        if (indice >= 0)
        {
            _usuarios[indice] = usuario;
        }
    }

}
