namespace Dumbo.Api.Integrations.Email;

public interface IEmailService
{
    void Enviar(string destinatario, string asunto, string texto, string html);
}
