namespace Dumbo.Api.Helpers;

/// <summary>
/// Más de 8 caracteres, al menos una mayúscula y al menos un número.
/// </summary>
public static class ValidadorContrasena
{
    public const string MensajeError = "La nueva contraseña no cumple los estándares de seguridad";

    public static bool EsSegura(string contrasena)
    {
        return !string.IsNullOrEmpty(contrasena)
            && contrasena.Length > 8
            && contrasena.Any(char.IsUpper)
            && contrasena.Any(char.IsDigit);
    }
}
