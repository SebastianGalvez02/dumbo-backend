using System.Text;

namespace Dumbo.Api.Integrations.Productos;

public static class LectorCsv
{
    public static IEnumerable<(int Numero, string[] Valores)> Leer(Stream archivo)
    {
        using var lector = new StreamReader(archivo, new UTF8Encoding(true, true),
            detectEncodingFromByteOrderMarks: false, leaveOpen: true);

        var valores = new List<string>();
        var campo = new StringBuilder();
        var entreComillas = false;
        var comillasCerradas = false;
        char? separador = null;
        var numero = 0;
        var inicio = 1;
        string? linea;

        while ((linea = LeerLinea(lector)) is not null)
        {
            numero++;
            if (entreComillas)
                campo.Append('\n');

            for (var i = 0; i < linea.Length; i++)
            {
                var caracter = linea[i];
                if (entreComillas)
                {
                    if (caracter != '"')
                        campo.Append(caracter);
                    else if (i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        campo.Append('"');
                        i++;
                    }
                    else
                    {
                        entreComillas = false;
                        comillasCerradas = true;
                    }
                    continue;
                }

                if (separador is null && caracter is (',' or ';'))
                    separador = caracter;

                if (caracter == separador)
                {
                    valores.Add(campo.ToString());
                    campo.Clear();
                    comillasCerradas = false;
                }
                else if (caracter == '"' && campo.Length == 0 && !comillasCerradas)
                    entreComillas = true;
                else if (caracter == '"' || comillasCerradas)
                    throw new InvalidDataException($"Comillas mal ubicadas en la fila {inicio} del CSV.");
                else
                    campo.Append(caracter);
            }

            if (entreComillas)
                continue;

            valores.Add(campo.ToString());
            yield return (inicio, valores.ToArray());
            inicio = numero + 1;
            valores.Clear();
            campo.Clear();
            comillasCerradas = false;
        }

        if (entreComillas)
            throw new InvalidDataException($"Faltan comillas de cierre en la fila {inicio} del CSV.");
    }

    private static string? LeerLinea(StreamReader lector)
    {
        try
        {
            return lector.ReadLine();
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("El CSV debe estar codificado en UTF-8.", ex);
        }
    }
}
