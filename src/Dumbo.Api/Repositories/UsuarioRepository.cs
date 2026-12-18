using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using MySqlConnector;

namespace Dumbo.Api.Repositories;

public class UsuarioRepository(MySqlDataSource origen) : IUsuarioRepository
{
    private const string Columnas = """
        id, nombres, apellidos, telefono, correo, contrasena_hash, rol, habilitado,
        debe_cambiar_contrasena, fecha_creacion, token_recuperacion_hash, token_recuperacion_expira
        """;

    public Usuario? ObtenerPorCorreo(string correo) => Buscar("correo = @valor", correo.Trim()).SingleOrDefault();
    public Usuario? ObtenerPorId(int id) => Buscar("id = @valor", id).SingleOrDefault();
    public List<Usuario> ListarTrabajadores() => Buscar("rol = @valor", nameof(Rol.Trabajador));
    public List<Usuario> ListarClientes() => Buscar("rol = @valor", nameof(Rol.Cliente));

    private List<Usuario> Buscar(string condicion, object valor)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"SELECT {Columnas} FROM usuarios WHERE {condicion} ORDER BY id";
        comando.Parameters.AddWithValue("@valor", valor);
        using var lector = comando.ExecuteReader();
        var usuarios = new List<Usuario>();
        while (lector.Read())
        {
            usuarios.Add(new Usuario
            {
                Id = lector.GetInt32("id"),
                Nombres = lector.GetString("nombres"),
                Apellidos = lector.GetString("apellidos"),
                Telefono = lector.GetString("telefono"),
                Correo = lector.GetString("correo"),
                ContrasenaHash = lector.GetString("contrasena_hash"),
                Rol = Enum.Parse<Rol>(lector.GetString("rol")),
                Habilitado = lector.GetBoolean("habilitado"),
                DebeCambiarContrasena = lector.GetBoolean("debe_cambiar_contrasena"),
                FechaCreacion = lector.GetDateTime("fecha_creacion"),
                TokenRecuperacionHash = lector.IsDBNull(10) ? null : lector.GetString(10),
                TokenRecuperacionExpira = lector.IsDBNull(11) ? null : lector.GetDateTime(11)
            });
        }
        return usuarios;
    }

    public bool CrearTrabajador(Usuario usuario) => Crear(usuario, Rol.Trabajador);
    public bool CrearCliente(Usuario usuario) => Crear(usuario, Rol.Cliente);

    private bool Crear(Usuario usuario, Rol rol)
    {
        usuario.Rol = rol;
        using var conexion = origen.OpenConnection();
        try
        {
            Insertar(conexion, usuario);
            return true;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return false;
        }
    }

    internal static void Insertar(MySqlConnection conexion, Usuario usuario, MySqlTransaction? transaccion = null)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = """
            INSERT INTO usuarios (nombres, apellidos, telefono, correo, contrasena_hash, rol,
                                  habilitado, debe_cambiar_contrasena, fecha_creacion)
            VALUES (@nombres, @apellidos, @telefono, @correo, @hash, @rol, @habilitado, @cambio, @fecha)
            """;
        comando.Parameters.AddWithValue("@nombres", usuario.Nombres);
        comando.Parameters.AddWithValue("@apellidos", usuario.Apellidos);
        comando.Parameters.AddWithValue("@telefono", usuario.Telefono);
        comando.Parameters.AddWithValue("@correo", usuario.Correo.Trim());
        comando.Parameters.AddWithValue("@hash", usuario.ContrasenaHash);
        comando.Parameters.AddWithValue("@rol", usuario.Rol.ToString());
        comando.Parameters.AddWithValue("@habilitado", usuario.Habilitado);
        comando.Parameters.AddWithValue("@cambio", usuario.DebeCambiarContrasena);
        comando.Parameters.AddWithValue("@fecha", usuario.FechaCreacion);
        comando.ExecuteNonQuery();
        usuario.Id = checked((int)comando.LastInsertedId);
    }

    public ResultadoGestion EditarTrabajador(int id, string nombres, string apellidos, string telefono, string correo)
    {
        try
        {
            var filas = Ejecutar("""
                UPDATE usuarios SET nombres = @nombres, apellidos = @apellidos, telefono = @telefono,
                    token_recuperacion_hash = IF(correo = @correo, token_recuperacion_hash, NULL),
                    token_recuperacion_expira = IF(correo = @correo, token_recuperacion_expira, NULL),
                    correo = @correo WHERE id = @id AND rol = 'Trabajador'
                """, ("@id", id), ("@nombres", nombres), ("@apellidos", apellidos),
                ("@telefono", telefono), ("@correo", correo.Trim()));
            return filas == 1 ? ResultadoGestion.Exitoso : ResultadoGestion.NoEncontrado;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return ResultadoGestion.CorreoDuplicado;
        }
    }

    public ResultadoGestion CambiarEstadoTrabajador(int id, bool habilitado)
    {
        var filas = Ejecutar("""
            UPDATE usuarios SET habilitado = @habilitado,
                token_recuperacion_hash = IF(@habilitado, token_recuperacion_hash, NULL),
                token_recuperacion_expira = IF(@habilitado, token_recuperacion_expira, NULL)
            WHERE id = @id AND rol = 'Trabajador'
            """, ("@habilitado", habilitado), ("@id", id));
        return filas == 1 ? ResultadoGestion.Exitoso : ResultadoGestion.NoEncontrado;
    }

    public bool GuardarRecuperacion(Usuario usuario, string tokenHash, DateTime expira) =>
        Ejecutar("""
            UPDATE usuarios SET token_recuperacion_hash = @token, token_recuperacion_expira = @expira
            WHERE id = @id AND correo = @correo AND habilitado AND contrasena_hash = @actual
            """, ("@id", usuario.Id), ("@correo", usuario.Correo), ("@actual", usuario.ContrasenaHash),
            ("@token", tokenHash), ("@expira", expira)) == 1;

    public bool CambiarContrasena(Usuario usuario, string nuevaHash, string? tokenHash = null) =>
        Ejecutar("""
            UPDATE usuarios SET contrasena_hash = @nueva, debe_cambiar_contrasena = FALSE,
                token_recuperacion_hash = NULL, token_recuperacion_expira = NULL
            WHERE id = @id AND habilitado AND contrasena_hash = @actual
              AND (@token IS NULL OR (token_recuperacion_hash = @token AND token_recuperacion_expira > UTC_TIMESTAMP(6)))
            """, ("@id", usuario.Id), ("@actual", usuario.ContrasenaHash), ("@nueva", nuevaHash), ("@token", tokenHash)) == 1;

    public ResultadoGestion EditarCliente(int id, string nombres, string apellidos, string telefono, string correo,
        bool puedeCambiarCorreo)
    {
        try
        {
            var filas = Ejecutar("""
                UPDATE usuarios SET nombres = @nombres, apellidos = @apellidos, telefono = @telefono,
                    token_recuperacion_hash = IF(correo = @correo, token_recuperacion_hash, NULL),
                    token_recuperacion_expira = IF(correo = @correo, token_recuperacion_expira, NULL),
                    correo = @correo WHERE id = @id AND rol = 'Cliente'
                      AND (@puedeCambiarCorreo OR BINARY correo = BINARY @correo)
                """, ("@id", id), ("@nombres", nombres), ("@apellidos", apellidos),
                ("@telefono", telefono), ("@correo", correo.Trim()), ("@puedeCambiarCorreo", puedeCambiarCorreo));
            if (filas == 1) return ResultadoGestion.Exitoso;
            return !puedeCambiarCorreo && ObtenerPorId(id) is { Rol: Rol.Cliente }
                ? ResultadoGestion.CorreoNoPermitido
                : ResultadoGestion.NoEncontrado;
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return ResultadoGestion.CorreoDuplicado;
        }
    }

    public ResultadoGestion CambiarEstadoCliente(int id, bool habilitado)
    {
        var filas = Ejecutar("""
            UPDATE usuarios SET habilitado = @habilitado,
                token_recuperacion_hash = IF(@habilitado, token_recuperacion_hash, NULL),
                token_recuperacion_expira = IF(@habilitado, token_recuperacion_expira, NULL)
            WHERE id = @id AND rol = 'Cliente'
            """, ("@habilitado", habilitado), ("@id", id));
        return filas == 1 ? ResultadoGestion.Exitoso : ResultadoGestion.NoEncontrado;
    }

    private int Ejecutar(string sql, params (string Nombre, object? Valor)[] parametros)
    {
        using var conexion = origen.OpenConnection();
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor);
        return comando.ExecuteNonQuery();
    }
}
