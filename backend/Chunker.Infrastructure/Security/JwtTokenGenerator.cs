using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Chunker.Infrastructure.Security;

/// <summary>
/// CONCEPTO: JWT (JSON Web Token).
/// Un JWT es un "carnet" firmado: header.payload.firma en base64. El payload
/// lleva CLAIMS (quién es el usuario); la firma HMAC-SHA256 con la clave del
/// servidor garantiza que nadie lo alteró. El servidor NO guarda sesiones:
/// cada request trae el token y la API solo verifica la firma (stateless).
/// Ojo: el payload va codificado, NO cifrado — nunca meter secretos en claims.
/// </summary>
public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _settings;

    // IOptions<T>: así llega la configuración tipada desde appsettings.json.
    public JwtTokenGenerator(IOptions<JwtSettings> options) => _settings = options.Value;

    public string GenerateToken(User user)
    {
        var claims = new[]
        {
            // "sub" (subject) = id del usuario: el claim estándar de identidad.
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("nombre", user.Nombre),
            // "jti": id único del token (útil para trazabilidad/revocación futura).
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,          // quién emite (esta API)
            audience: _settings.Audience,      // para quién (el frontend)
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
