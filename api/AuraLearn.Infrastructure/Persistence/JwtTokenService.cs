using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Infrastructure.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Emisión de tokens JWT con los claims sub (id), email y role.
/// La clave y el issuer vienen de <see cref="JwtSettings"/>, la misma instancia
/// que usa la validación: si el emisor recibiera un issuer vacío, el token
/// saldría sin <c>aud</c> y el propio API lo rechazaría con
/// <c>invalid_token</c>.
/// </summary>
public class JwtTokenService(JwtSettings settings) : IJwtTokenService
{
    public string GenerateToken(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("name", user.FullName),
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(settings.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
