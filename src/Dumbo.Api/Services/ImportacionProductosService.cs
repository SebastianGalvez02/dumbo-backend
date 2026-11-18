using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Dumbo.Api.DTOs.Productos;
using Dumbo.Api.Integrations.Productos;
using Dumbo.Api.Interfaces;

namespace Dumbo.Api.Services;

public class ImportacionProductosService
{
    private const int MaxFilas = 10_000;
    private readonly IProductoService _productos;

    public ImportacionProductosService(IProductoService productos)
    {
        _productos = productos;
    }

    public ResultadoImportacionDto Importar(Stream archivo, string extension)
    {
        var origen = extension.ToLowerInvariant() switch
        {
            ".csv" => LectorCsv.Leer(archivo),
            ".xlsx" => LectorExcel.Leer(archivo),
            _ => throw new InvalidDataException("El archivo debe tener formato CSV o XLSX.")
        };

        // Leer el archivo completo antes de registrar productos evita altas en archivos dañados.
        var filas = origen.Where(f => f.Valores.Any(v => !string.IsNullOrWhiteSpace(v)))
            .Take(MaxFilas + 2).ToList();
        if (filas.Count > MaxFilas + 1)
            throw new InvalidDataException($"El archivo supera el máximo de {MaxFilas} productos.");
        if (filas.Count == 0)
            throw new InvalidDataException("El archivo está vacío.");

        var cabecera = filas[0].Valores;
        var columnas = ObtenerColumnas(cabecera);
        if (filas.Count == 1)
            throw new InvalidDataException("El archivo contiene encabezados, pero no tiene productos.");

        int registrados = 0;
        var errores = new List<ErrorFilaProductoDto>();
        foreach (var (numero, valores) in filas.Skip(1))
        {
            var motivos = new List<string>();
            if (valores.Skip(cabecera.Length).Any(v => !string.IsNullOrWhiteSpace(v)))
                motivos.Add("La fila contiene datos fuera de las columnas del encabezado.");

            var producto = LeerProducto(valores, columnas, motivos);
            if (motivos.Count == 0 && _productos.Crear(producto) is null)
                motivos.Add("El código del producto ya está registrado.");

            if (motivos.Count == 0)
                registrados++;
            else
                errores.Add(new ErrorFilaProductoDto(numero, motivos));
        }
        return new ResultadoImportacionDto(registrados, errores);
    }

    private static Dictionary<string, int> ObtenerColumnas(string[] cabecera)
    {
        var columnas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < cabecera.Length; i++)
        {
            var texto = cabecera[i].Trim().Normalize(NormalizationForm.FormD);
            var nombre = string.Concat(texto.Where(c =>
                CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
            if (nombre.Length > 0 && !columnas.TryAdd(nombre, i))
                throw new InvalidDataException($"La columna '{cabecera[i]}' está repetida.");
        }
        foreach (var campo in new[] { "codigo", "nombre", "categoria", "precio", "stock" })
        {
            if (!columnas.ContainsKey(campo))
                throw new InvalidDataException($"Falta la columna obligatoria '{campo}'.");
        }
        return columnas;
    }

    private static CrearProductoDto LeerProducto(string[] valores, Dictionary<string, int> columnas,
        List<string> motivos)
    {
        string? Campo(string nombre) => columnas.TryGetValue(nombre, out var i) && i < valores.Length
            ? valores[i]?.Trim() : null;

        var textoPrecio = Campo("precio");
        var textoStock = Campo("stock");
        decimal? precio = null;
        int? stock = null;
        if (!string.IsNullOrEmpty(textoPrecio))
        {
            if (decimal.TryParse(textoPrecio.Replace(',', '.'), NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
                precio = valor;
            else
                motivos.Add("El precio debe ser un número decimal válido.");
        }
        if (!string.IsNullOrEmpty(textoStock))
        {
            if (int.TryParse(textoStock, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valor))
                stock = valor;
            else
                motivos.Add("El stock debe ser un número entero válido.");
        }
        var producto = new CrearProductoDto
        {
            Codigo = Campo("codigo") ?? "", Nombre = Campo("nombre") ?? "",
            Categoria = Campo("categoria") ?? "", Descripcion = Campo("descripcion"),
            Marca = Campo("marca"), Imagen = Campo("imagen"), Precio = precio, Stock = stock
        };
        var validaciones = new List<ValidationResult>();
        Validator.TryValidateObject(producto, new ValidationContext(producto), validaciones, true);
        foreach (var error in validaciones)
        {
            // Un valor mal formado ya tiene un mensaje más específico que "obligatorio".
            if ((error.MemberNames.Contains(nameof(producto.Precio)) && precio is null && !string.IsNullOrEmpty(textoPrecio))
                || (error.MemberNames.Contains(nameof(producto.Stock)) && stock is null && !string.IsNullOrEmpty(textoStock)))
                continue;
            motivos.Add(error.ErrorMessage ?? "El producto contiene datos inválidos.");
        }
        return producto;
    }
}
