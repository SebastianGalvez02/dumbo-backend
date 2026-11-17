using Dumbo.Api.Models;

namespace Dumbo.Api.Interfaces;

public interface ITokenService
{
    TokenGenerado GenerarToken(Usuario usuario);
}

public record TokenGenerado(string Token, DateTime Expira);
