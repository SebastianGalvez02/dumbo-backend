using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;


namespace Dumbo.Api.Integrations.Email;

/// <summary>
/// Envía correos por SMTP. En DEV apunta a Mailpit,
/// que atrapa los correos y los muestra en http://localhost:8025.
/// </summary>
public class EmailServiceSmtp : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailServiceSmtp> _logger;

    public EmailServiceSmtp(IConfiguration config, ILogger<EmailServiceSmtp> logger)
    {
        _config = config;
        _logger = logger;
    }

    public void Enviar(string destinatario, string asunto, string texto, string html)
    {
        var smtp = _config.GetSection("Smtp");

        using var mensaje = new MailMessage
        {
            From = new MailAddress(smtp["Remitente"]!, smtp["RemitenteNombre"]),
            Subject = asunto,
            Body = texto,
            IsBodyHtml = false
        };
        mensaje.To.Add(destinatario);
        mensaje.AlternateViews.Add(
            AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, MediaTypeNames.Text.Html));

        using var cliente = new SmtpClient(smtp["Host"], smtp.GetValue<int>("Port"))
        {
            EnableSsl = smtp.GetValue<bool>("UsarSsl")
        };

        // Solo si hay credenciales.
        if (!string.IsNullOrEmpty(smtp["Usuario"]))
        {
            cliente.Credentials = new NetworkCredential(smtp["Usuario"], smtp["Contrasena"]);
        }

        try
        {
            cliente.Send(mensaje);
            _logger.LogInformation("Correo enviado a {Destinatario}", destinatario);
        }
        catch (SmtpException ex)
        {
            // No se lanza el error para no revelar al usuario si el correo existe.
            _logger.LogError(ex, "No se pudo enviar el correo a {Destinatario}", destinatario);
        }
    }
}
