using System.Globalization;
using System.Text;

namespace Dumbo.Api.Helpers;

/// <summary>
/// Genera la contraseña inicial a partir del nombre y apellido: 
/// primer nombre + primer apellido, sin tildes.
/// </summary>
public static class GeneradorContrasena
{
    public static string Inicial(string nombres, string apellidos)
    {
        return PrimeraPalabra(nombres) + PrimeraPalabra(apellidos);
    }

    private static string PrimeraPalabra(string texto)
    {
        var palabra = texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
        var letras = palabra.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letras).Normalize(NormalizationForm.FormC);
    }
}
