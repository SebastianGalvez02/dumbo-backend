using System.Security.Claims;
using System.Text;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Models;
using Dumbo.Api.Helpers;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Dumbo.Api.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public TokenGenerado GenerarToken(Usuario usuario)
    {
        var jwt = _config.GetSection("Jwt");
        var expira = DateTime.UtcNow.AddMinutes(jwt.GetValue<int>("ExpiracionMinutos"));
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Correo),
            new("name", $"{usuario.Nombres} {usuario.Apellidos}"),
            new("role", usuario.Rol.ToString())
        };

        // Si debe cambiar su contraseña, el token queda limitado
        if (usuario.DebeCambiarContrasena)
        {
            claims.Add(new Claim(Politicas.ClaimCambioPendiente, "true"));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = jwt["Issuer"],
            Audience = jwt["Audience"],
            Expires = expira,
            SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return new TokenGenerado(token, expira);
    }

}
