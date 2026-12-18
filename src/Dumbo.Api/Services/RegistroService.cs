using Dumbo.Api.DTOs.Clientes;
using Dumbo.Api.Helpers;
using Dumbo.Api.Integrations.Email;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Dumbo.Api.Services;

public class RegistroService : IRegistroService
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<Usuario> _hasher = new();

    public RegistroService(IUsuarioRepository usuarios, IEmailService emailService, IConfiguration config)
    {
        _usuarios = usuarios;
        _emailService = emailService;
        _config = config;
    }

    public RegistroClienteResultado? RegistrarCliente(RegistrarClienteDto request)
    {
        var cliente = new Usuario
        {
            Nombres = request.Nombres.Trim(),
            Apellidos = request.Apellidos.Trim(),
            Telefono = request.Telefono.Trim(),
            Correo = request.Correo.Trim(),
            Rol = Rol.Cliente,
            Habilitado = true,
            DebeCambiarContrasena = true // debe cambiarla al iniciar sesión
        };

        var contrasenaInicial = GeneradorContrasena.Inicial(cliente.Nombres, cliente.Apellidos);
        cliente.ContrasenaHash = _hasher.HashPassword(cliente, contrasenaInicial);

        if (!_usuarios.CrearCliente(cliente))
        {
            return null; // correo duplicado
        }

        var correoEnviado = EnviarBienvenida(cliente, contrasenaInicial);
        return new RegistroClienteResultado(ComoRespuesta(cliente), correoEnviado);
    }

    private bool EnviarBienvenida(Usuario cliente, string contrasenaInicial)
    {
        return _emailService.Enviar(
            cliente.Correo,
            "Bienvenido a Dumbo Supermercados",
            $"Hola {cliente.Nombres},\n\n" +
            "Tu cuenta fue creada correctamente.\n\n" +
            $"Correo: {cliente.Correo}\n" +
            $"Contraseña inicial: {contrasenaInicial}\n\n" +
            $"Inicia sesión en {_config["Frontend:Url"]}/login. " +
            "Por seguridad, deberás cambiar tu contraseña la primera vez que ingreses.",
            PlantillasCorreo.Bienvenida(cliente.Nombres, cliente.Correo, contrasenaInicial,
                $"{_config["Frontend:Url"]}/login"));
    }

    public List<ClienteResponseDto> ListarClientes()
    {
        return _usuarios.ListarClientes().Select(ComoRespuesta).ToList();
    }

    private static ClienteResponseDto ComoRespuesta(Usuario cliente)
    {
        return new ClienteResponseDto(cliente.Id, cliente.Nombres, cliente.Apellidos,
            cliente.Telefono, cliente.Correo, cliente.Habilitado);
    }
}
