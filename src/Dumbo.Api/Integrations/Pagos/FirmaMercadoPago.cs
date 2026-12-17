
using System.Security.Cryptography;
using System.Text;

namespace Dumbo.Api.Integrations.Pagos;

internal static class FirmaMercadoPago
{
    public static bool EsValida(string ordenId, string requestId, string firma, string secreto)
    {
        string? ts = null;
        string? v1 = null;
        foreach (var parte in firma.Split(',', StringSplitOptions.TrimEntries))
        {
            var campos = parte.Split('=', 2, StringSplitOptions.TrimEntries);
            if (campos.Length != 2)
                return false;

            switch (campos[0])
            {
                case "ts" when ts is null:
                    ts = campos[1];
                    break;
                case "v1" when v1 is null:
                    v1 = campos[1];
                    break;
                case "ts" or "v1":
                    return false;
            }
        }

        Span<byte> recibida = stackalloc byte[32];
        if (string.IsNullOrEmpty(requestId) || string.IsNullOrEmpty(ts) || !ts.All(char.IsAsciiDigit) ||
            v1?.Length != 64 || Convert.FromHexString(v1, recibida, out _, out _) != System.Buffers.OperationStatus.Done)
            return false;

        var manifiesto = $"id:{ordenId.ToLowerInvariant()};request-id:{requestId};ts:{ts};";
        var esperada = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secreto), Encoding.UTF8.GetBytes(manifiesto));
        return CryptographicOperations.FixedTimeEquals(esperada, recibida);
    }
}
