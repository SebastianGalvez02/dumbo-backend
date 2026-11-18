using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace Dumbo.Api.Integrations.Productos;

public static class LectorExcel
{
    private const int MaxColumnas = 256;
    private const int MaxFilas = 10001; // Encabezado y hasta 10 000 productos.
    private const int MaxBytesXml = 8 * 1024 * 1024;

    public static IEnumerable<(int Numero, string[] Valores)> Leer(Stream archivo)
    {
        try
        {
            using var zip = new ZipArchive(archivo, ZipArchiveMode.Read, leaveOpen: true);
            var libro = CargarXml(zip, "xl/workbook.xml");
            var ns = libro.Name.Namespace;
            var hoja = libro.Element(ns + "sheets")?.Elements(ns + "sheet").FirstOrDefault();
            var id = hoja?.Attributes().FirstOrDefault(a => a.Name.LocalName == "id")?.Value;
            var relaciones = CargarXml(zip, "xl/_rels/workbook.xml.rels");
            var destino = relaciones.Elements().FirstOrDefault(r => id != null &&
                (string?)r.Attribute("Id") == id && EsRelacion(r, "worksheet"));
            if (destino is null)
                throw new InvalidDataException("No se encontró la primera hoja de cálculo.");

            var compartidas = relaciones.Elements().FirstOrDefault(r => EsRelacion(r, "sharedStrings"));
            var textos = compartidas is null ? Array.Empty<string>() :
                CargarXml(zip, Ruta(compartidas)).Elements(ns + "si").Select(Texto).ToArray();
            var datos = CargarXml(zip, Ruta(destino)).Element(ns + "sheetData")
                ?? throw new InvalidDataException("La hoja de Excel no contiene datos de celdas.");

            var resultado = new List<(int, string[])>();
            var anterior = 0;
            foreach (var fila in datos.Elements(ns + "row"))
            {
                if (resultado.Count >= MaxFilas)
                    throw new InvalidDataException("El archivo Excel supera las 10 001 filas.");
                var numero = anterior + 1;
                if (fila.Attribute("r") is { } r &&
                    (!int.TryParse(r.Value, out numero) || numero <= anterior || numero > 1048576))
                    throw new InvalidDataException("La numeración de filas de Excel es inválida.");

                var valores = new List<string>();
                foreach (var celda in fila.Elements(ns + "c"))
                {
                    var columna = celda.Attribute("r") is { } referencia
                        ? Columna(referencia.Value, numero) : valores.Count;
                    if (columna < valores.Count || columna >= MaxColumnas)
                        throw new InvalidDataException($"La fila {numero} contiene columnas inválidas o supera el límite de {MaxColumnas}.");
                    while (valores.Count < columna)
                        valores.Add(string.Empty);
                    var valor = celda.Element(ns + "v")?.Value ?? string.Empty;
                    switch ((string?)celda.Attribute("t"))
                    {
                        case "inlineStr":
                            valor = celda.Element(ns + "is") is { } literal ? Texto(literal) : string.Empty;
                            break;
                        case "s":
                            if (!int.TryParse(valor, out var indice) || indice < 0 || indice >= textos.Length)
                                throw new InvalidDataException($"Referencia de texto inválida en la fila {numero}.");
                            valor = textos[indice];
                            break;
                    }
                    valores.Add(valor);
                }
                resultado.Add((numero, valores.ToArray()));
                anterior = numero;
            }
            return resultado;
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException("El documento Excel contiene XML inválido.", ex);
        }
    }

    private static bool EsRelacion(XElement elemento, string tipo) =>
        ((string?)elemento.Attribute("Type"))?.EndsWith("/" + tipo, StringComparison.Ordinal) == true &&
        (string?)elemento.Attribute("TargetMode") != "External";

    private static string Ruta(XElement relacion)
    {
        var destino = (string?)relacion.Attribute("Target");
        if (string.IsNullOrWhiteSpace(destino) || destino.Contains(':') || destino.Contains('\\'))
            throw new InvalidDataException("La referencia interna del documento Excel es inválida.");
        return destino.StartsWith('/') ? destino.TrimStart('/') : "xl/" + destino;
    }

    private static XElement CargarXml(ZipArchive zip, string nombre)
    {
        var entrada = zip.GetEntry(nombre) ?? throw new InvalidDataException("El documento Excel está incompleto.");
        if (entrada.Length > MaxBytesXml)
            throw new InvalidDataException("Una sección del archivo Excel excede los 8 MiB.");
        using var stream = entrada.Open();
        using var lector = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxBytesXml
        });
        return XDocument.Load(lector).Root ?? throw new InvalidDataException("El documento Excel está vacío.");
    }

    private static string Texto(XElement elemento)
    {
        var ns = elemento.Name.Namespace;
        return string.Concat(elemento.Elements().Select(e => e.Name == ns + "t" ? e.Value :
            e.Name == ns + "r" ? e.Element(ns + "t")?.Value : null));
    }

    private static int Columna(string referencia, int fila)
    {
        var i = 0;
        var columna = 0;
        while (i < referencia.Length && referencia[i] is >= 'A' and <= 'Z')
        {
            columna = columna * 26 + referencia[i++] - 'A' + 1;
            if (columna > MaxColumnas)
                throw new InvalidDataException($"La fila {fila} supera las {MaxColumnas} columnas.");
        }
        if (i == 0 || !int.TryParse(referencia.AsSpan(i), out var numero) || numero != fila)
            throw new InvalidDataException($"Referencia de celda inválida en la fila {fila}.");
        return columna - 1;
    }
}
