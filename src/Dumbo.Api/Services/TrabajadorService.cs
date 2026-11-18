using System.Globalization;
using System.Text;
using Dumbo.Api.DTOs.Trabajadores;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Dumbo.Api.Services;

public class TrabajadorService : ITrabajadorService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly PasswordHasher<Usuario> _hasher = new();

    public TrabajadorService(IUsuarioRepository usuarios)
    {
        _usuarios = usuarios;
    }

    public List<TrabajadorResponseDto> Listar()
    {
        return _usuarios.ListarTrabajadores().Select(ComoRespuesta).ToList();
    }

    public TrabajadorResponseDto? Crear(CrearTrabajadorDto request)
    {
        var usuario = new Usuario
        {
            Nombres = request.Nombres.Trim(),
            Apellidos = request.Apellidos.Trim(),
            Telefono = request.Telefono.Trim(),
            Correo = request.Correo.Trim(),
            Rol = Rol.Trabajador,
            Habilitado = true,
            DebeCambiarContrasena = true
        };

        var inicial = PrimeraPalabra(usuario.Nombres) + PrimeraPalabra(usuario.Apellidos);
        usuario.ContrasenaHash = _hasher.HashPassword(usuario, inicial);
        return _usuarios.CrearTrabajador(usuario) ? ComoRespuesta(usuario) : null;
    }

    public ResultadoGestion Editar(int id, EditarTrabajadorDto request)
    {
        return _usuarios.EditarTrabajador(id, request.Nombres.Trim(), request.Apellidos.Trim(),
            request.Telefono.Trim(), request.Correo.Trim());
    }

    public ResultadoGestion CambiarEstado(int id, bool habilitado)
    {
        return _usuarios.CambiarEstadoTrabajador(id, habilitado);
    }

    private static string PrimeraPalabra(string texto)
    {
        var palabra = texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        var letras = palabra.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letras).Normalize(NormalizationForm.FormC);
    }

    private static TrabajadorResponseDto ComoRespuesta(Usuario usuario)
    {
        return new TrabajadorResponseDto(usuario.Id, usuario.Nombres, usuario.Apellidos,
            usuario.Telefono, usuario.Correo, usuario.Habilitado);
    }
}
