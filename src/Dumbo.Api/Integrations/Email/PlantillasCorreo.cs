using System.Net;

namespace Dumbo.Api.Integrations.Email;

/// <summary>Diseño HTML de los correos. Los estilos van en cada etiqueta porque Gmail y Outlook ignoran el CSS externo.</summary>
public static class PlantillasCorreo
{
    public static string Bienvenida(string nombres, string correo, string contrasenaInicial, string enlace) =>
        Base(
            "¡Te damos la bienvenida!",
            $"""
            <p style="margin:0 0 16px">Hola <strong>{Html(nombres)}</strong>, tu cuenta fue creada correctamente. Estos son tus datos para ingresar:</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f5ef;border-radius:12px">
              <tr>
                <td style="padding:18px 20px;font-size:14px;line-height:1.8;color:#18302a">
                  <span style="color:#71807b">Correo:</span> <strong>{Html(correo)}</strong><br>
                  <span style="color:#71807b">Contraseña inicial:</span> <strong>{Html(contrasenaInicial)}</strong>
                </td>
              </tr>
            </table>
            """,
            "Iniciar sesión",
            enlace,
            "Por seguridad, deberás cambiar tu contraseña la primera vez que ingreses.");

    public static string Recuperacion(string nombres, string enlace, int minutosValidez) =>
        Base(
            "Restablece tu contraseña",
            $"""
            <p style="margin:0">Hola <strong>{Html(nombres)}</strong>, recibimos una solicitud para restablecer tu contraseña. Presiona el botón para crear una nueva.</p>
            """,
            "Restablecer contraseña",
            enlace,
            $"El enlace expira en {minutosValidez} minutos. Si no solicitaste este cambio, ignora este correo.");

    private static string Base(string titulo, string contenido, string textoBoton, string enlace, string nota) =>
        $"""
        <!DOCTYPE html>
        <html lang="es">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>{titulo}</title>
        </head>
        <body style="margin:0;padding:0;background:#f4f5ef">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f5ef">
            <tr>
              <td align="center" style="padding:32px 16px">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border:1px solid #dfe5df;border-radius:16px;font-family:Arial,Helvetica,sans-serif">
                  <tr>
                    <td style="background:#092f28;border-radius:16px 16px 0 0;padding:24px 32px;color:#ffffff;font-size:20px;font-weight:bold">
                      Dumbo <span style="color:#f19a55">Supermercados</span>
                    </td>
                  </tr>
                  <tr>
                    <td style="padding:32px;color:#18302a;font-size:15px;line-height:1.6">
                      <h1 style="margin:0 0 16px;color:#092f28;font-size:24px;line-height:1.3">{titulo}</h1>
                      {contenido}
                      <table role="presentation" cellpadding="0" cellspacing="0" style="margin:26px 0">
                        <tr>
                          <td style="background:#145c45;border-radius:10px">
                            <a href="{Html(enlace)}" style="display:inline-block;padding:14px 26px;color:#ffffff;font-size:15px;font-weight:bold;text-decoration:none">{textoBoton}</a>
                          </td>
                        </tr>
                      </table>
                      <p style="margin:0 0 18px;color:#71807b;font-size:13px">{nota}</p>
                      <p style="margin:0;border-top:1px solid #dfe5df;padding-top:18px;color:#71807b;font-size:12px;word-break:break-all">
                        Si el botón no funciona, copia este enlace en tu navegador:<br>
                        <a href="{Html(enlace)}" style="color:#1b7054">{Html(enlace)}</a>
                      </p>
                    </td>
                  </tr>
                </table>
                <p style="margin:18px 0 0;color:#71807b;font-family:Arial,Helvetica,sans-serif;font-size:12px">Correo automático de Dumbo Supermercados. No respondas a este mensaje.</p>
              </td>
            </tr>
          </table>
        </body>
        </html>
        """;

    /// <summary>Evita que un dato escrito por el usuario (como su nombre) se interprete como HTML.</summary>
    private static string Html(string texto) => WebUtility.HtmlEncode(texto);
}