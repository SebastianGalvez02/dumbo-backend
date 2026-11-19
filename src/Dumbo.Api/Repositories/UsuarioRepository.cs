using Dumbo.Api.Data;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;

namespace Dumbo.Api.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly List<Usuario> _usuarios = DatosPrueba.ObtenerUsuarios();
    private readonly object _candado = new();

    public Usuario? ObtenerPorCorreo(string correo)
    {
        lock (_candado)
        {
            return BuscarPorCorreo(correo);
        }
    }

    private Usuario? BuscarPorCorreo(string correo)
    {
        return _usuarios.FirstOrDefault(u =>
            u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public Usuario? ObtenerPorId(int id)
    {
        lock (_candado)
        {
            return _usuarios.FirstOrDefault(u => u.Id == id);
        }
    }

    public void Actualizar(Usuario usuario)
    {
        lock (_candado)
        {
            var indice = _usuarios.FindIndex(u => u.Id == usuario.Id);
            if (indice >= 0)
            {
                _usuarios[indice] = usuario;
            }
        }
    }

    public List<Usuario> ListarTrabajadores()
    {
        lock (_candado)
        {
            return _usuarios.Where(u => u.Rol == Rol.Trabajador).ToList();
        }
    }

    public List<Usuario> ListarClientes()
    {
        lock (_candado)
        {
            return _usuarios.Where(u => u.Rol == Rol.Cliente).ToList();
        }
    }

    public bool CrearTrabajador(Usuario usuario)
    {
        lock (_candado)
        {
            if (BuscarPorCorreo(usuario.Correo) is not null)
            {
                return false;
            }

            usuario.Id = _usuarios.Select(u => u.Id).DefaultIfEmpty().Max() + 1;
            usuario.Correo = usuario.Correo.Trim();
            usuario.Rol = Rol.Trabajador;
            _usuarios.Add(usuario);
            return true;
        }
    }

    public ResultadoGestion EditarTrabajador(int id, string nombres, string apellidos, string telefono, string correo)
    {
        lock (_candado)
        {
            var trabajador = BuscarTrabajador(id);
            if (trabajador is null)
            {
                return ResultadoGestion.NoEncontrado;
            }

            var titular = BuscarPorCorreo(correo);
            if (titular is not null && titular.Id != id)
            {
                return ResultadoGestion.CorreoDuplicado;
            }

            trabajador.Nombres = nombres;
            trabajador.Apellidos = apellidos;
            trabajador.Telefono = telefono;
            trabajador.Correo = correo.Trim();
            return ResultadoGestion.Exitoso;
        }
    }

    public ResultadoGestion CambiarEstadoTrabajador(int id, bool habilitado)
    {
        lock (_candado)
        {
            var trabajador = BuscarTrabajador(id);
            if (trabajador is null)
            {
                return ResultadoGestion.NoEncontrado;
            }

            trabajador.Habilitado = habilitado;
            return ResultadoGestion.Exitoso;
        }
    }

    private Usuario? BuscarTrabajador(int id)
    {
        return _usuarios.FirstOrDefault(u => u.Id == id && u.Rol == Rol.Trabajador);
    }

    public bool CrearCliente(Usuario usuario)
    {
        lock (_candado)
        {
            if (BuscarPorCorreo(usuario.Correo) is not null)
            {
                return false;
            }

            usuario.Id = _usuarios.Select(u => u.Id).DefaultIfEmpty().Max() + 1;
            usuario.Correo = usuario.Correo.Trim();
            usuario.Rol = Rol.Cliente;
            _usuarios.Add(usuario);
            return true;
        }
    }
}
