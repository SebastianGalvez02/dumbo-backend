namespace Dumbo.Api.Integrations.Email;

public interface IEmailService
{
    bool Enviar(string destinatario, string asunto, string texto, string html);
}
