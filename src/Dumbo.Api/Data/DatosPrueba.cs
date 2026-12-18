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

    public static List<Usuario> ObtenerUsuarios(DateTime fecha)
    {
        return
        [
            Crear("Ana", "Rojas", "+56911111111", "admin@dumbo.test", "Admin1234", Rol.Administrador, fecha),
            Crear("Pedro", "Soto", "+56922222222", "trabajador@dumbo.test", "Trabajador123", Rol.Trabajador, fecha),
            Crear("María", "González", "+56933333333", "cliente@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Luis", "Muñoz", "+56944444444", "deshabilitado@dumbo.test", "Cliente123", Rol.Cliente, fecha,
                habilitado: false),
            Crear("Juan", "Pérez", "+56955555555", "nuevo@dumbo.test", "JuanPerez", Rol.Cliente, fecha,
                debeCambiarContrasena: true),
            Crear("Camila", "Vargas", "+56910000002", "trabajador02@dumbo.test", "Trabajador123", Rol.Trabajador, fecha),
            Crear("Diego", "Silva", "+56910000003", "trabajador03@dumbo.test", "DiegoSilva", Rol.Trabajador, fecha, debeCambiarContrasena: true),
            Crear("Valentina", "Torres", "+56910000004", "trabajador04@dumbo.test", "Trabajador123", Rol.Trabajador, fecha, habilitado: false),
            Crear("Sofía", "Contreras", "+56920000002", "cliente02@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Matías", "Fuentes", "+56920000003", "cliente03@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Daniela", "Morales", "+56920000004", "cliente04@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Felipe", "Herrera", "+56920000005", "cliente05@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Isabel", "Castro", "+56920000006", "cliente06@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Andrés", "Rivas", "+56920000007", "cliente07@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Paula", "Vega", "+56920000008", "cliente08@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Javier", "Molina", "+56920000009", "cliente09@dumbo.test", "Cliente123", Rol.Cliente, fecha),
            Crear("Carolina", "Navarro", "+56920000010", "cliente10@dumbo.test", "Cliente123", Rol.Cliente, fecha, habilitado: false)
        ];
    }

    public static List<Producto> ObtenerProductos()
    {
        return
        [
            Producto(1, "Arroz grado 2 1 kg", "Abarrotes", "Campo", 1590, 150),
            Producto(2, "Tallarines 400 g", "Abarrotes", "Campo", 990, 130),
            Producto(3, "Harina sin polvos 1 kg", "Abarrotes", "Molino", 1290, 110),
            Producto(4, "Aceite vegetal 1 L", "Abarrotes", "Sol", 2490, 100),
            Producto(5, "Azúcar 1 kg", "Abarrotes", "Molino", 1390, 120),
            Producto(6, "Lentejas 500 g", "Abarrotes", "Campo", 1690, 90),
            Producto(7, "Atún en agua 170 g", "Abarrotes", "Costa", 1790, 95),
            Producto(8, "Bebida cola 1.5L", "Bebidas", "Refresco", 1890, 140),
            Producto(9, "Bebida cola 1,5 lts", "Bebidas", "Refresco", 1990, 110),
            Producto(10, "Bebida cola 2 L", "Bebidas", "Refresco", 2490, 100),
            Producto(11, "Bebida cola 1.5 L", "Bebidas", "Brisa", 1790, 80),
            Producto(12, "Agua mineral 500 ml", "Bebidas", "Cordillera", 690, 150),
            Producto(13, "Jugo de naranja 1 L", "Bebidas", "Valle", 1590, 100),
            Producto(14, "Té helado 500 ml", "Bebidas", "Brisa", 1190, 85),
            Producto(15, "Leche entera 1L", "Lácteos", "Pradera", 1190, 140),
            Producto(16, "Leche entera 1 litro", "Lácteos", "Pradera", 1290, 110),
            Producto(17, "Leche descremada 1 L", "Lácteos", "Pradera", 1250, 100),
            Producto(18, "Yogur natural 125 g", "Lácteos", "Pradera", 450, 120),
            Producto(19, "Queso laminado 250 g", "Lácteos", "Sierra", 2990, 90),
            Producto(20, "Mantequilla 250 g", "Lácteos", "Sierra", 2490, 90),
            Producto(21, "Crema de leche 200 ml", "Lácteos", "Pradera", 1090, 80),
            Producto(22, "Detergente ropa 1 kg", "Limpieza", "Nítido", 3890, 100),
            Producto(23, "Detergente en polvo 1000 g", "Limpieza", "Nítido", 3990, 100),
            Producto(24, "Lavalozas 750 ml", "Limpieza", "Nítido", 1990, 90),
            Producto(25, "Cloro 1 L", "Limpieza", "Claro", 990, 80),
            Producto(26, "Papel higiénico 4 rollos", "Limpieza", "Suave", 2490, 120),
            Producto(27, "Jabón líquido 500 ml", "Limpieza", "Suave", 2190, 80),
            Producto(28, "Limpiador multiuso 900 ml", "Limpieza", "Claro", 1690, 90),
            Producto(29, "Manzana roja 1 kg", "Frutas y verduras", "Huerto", 1890, 100),
            Producto(30, "Plátano 1 kg", "Frutas y verduras", "Huerto", 1490, 100),
            Producto(31, "Naranja 1 kg", "Frutas y verduras", "Huerto", 1290, 90),
            Producto(32, "Papa 1 kg", "Frutas y verduras", "Huerto", 990, 65),
            Producto(33, "Tomate 1 kg", "Frutas y verduras", "Huerto", 1790, 0),
            Producto(34, "Zanahoria 1 kg", "Frutas y verduras", "Huerto", 890, 2),
            Producto(35, "Palta 1 kg", "Frutas y verduras", "Huerto", 4990, 4)
        ];
    }

    private static Usuario Crear(string nombres, string apellidos, string telefono,
        string correo, string contrasena, Rol rol, DateTime fecha,
        bool habilitado = true, bool debeCambiarContrasena = false)
    {
        var usuario = new Usuario
        {
            Nombres = nombres,
            Apellidos = apellidos,
            Telefono = telefono,
            Correo = correo,
            Rol = rol,
            Habilitado = habilitado,
            DebeCambiarContrasena = debeCambiarContrasena,
            FechaCreacion = fecha
        };
        usuario.ContrasenaHash = Hasher.HashPassword(usuario, contrasena);
        return usuario;
    }

    private static Producto Producto(int numero, string nombre, string categoria, string marca, decimal precio, int stock)
        => new()
        {
            Codigo = $"DEMO-{numero:000}",
            Nombre = nombre,
            Categoria = categoria,
            Marca = marca,
            Precio = precio,
            Stock = stock
        };
}
