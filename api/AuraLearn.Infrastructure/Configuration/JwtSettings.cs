using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Configuración JWT resuelta y validada, compartida por la emisión
/// (<c>JwtTokenService</c>) y la validación (<c>AddJwtBearer</c>).
///
/// Existe porque ambas mitades deben coincidir exactamente: si el emisor y el
/// validador leen valores distintos —o el emisor recibe una cadena vacía— los
/// tokens se generan sin <c>iss</c>/<c>aud</c> y el validador los rechaza con
/// <c>invalid_token</c>. Al centralizarlo aquí, un valor en blanco no puede
/// llegar a ninguno de los dos lados.
/// </summary>
public sealed record JwtSettings(string Key, string Issuer)
{
    /// <summary>Issuer por defecto (coincide con <c>appsettings.json</c>).</summary>
    public const string DefaultIssuer = "AuraLearn.Api";

    /// <summary>
    /// Mínimo real de HS256 en Microsoft.IdentityModel (128 bits). Por debajo,
    /// la firma falla recién al emitir el primer token (500 en el login).
    /// </summary>
    public const int MinimumKeyBytes = 16;

    /// <summary>Tamaño recomendado para HS256 (256 bits).</summary>
    public const int RecommendedKeyBytes = 32;

    /// <summary>
    /// Resuelve la configuración desde <c>Jwt:Key</c> y <c>Jwt:Issuer</c>.
    /// <paramref name="read"/> abstrae el lector de configuración (variables de
    /// entorno incluidas) para poder probarlo sin arrancar la aplicación.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Falta la clave, está en blanco o es más corta que el mínimo de HS256.
    /// </exception>
    public static JwtSettings Resolve(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        // IsNullOrWhiteSpace, no "?? default": una variable de entorno definida
        // como cadena vacía (Jwt__Issuer="") gana sobre appsettings.json y no la
        // atrapa el operador ?? — es exactamente el fallo que dejó el API de
        // producción emitiendo tokens sin audiencia.
        var key = Clean(read("Jwt:Key"))
            ?? throw new InvalidOperationException(
                "Jwt:Key no configurado. Define la variable Jwt__Key (>= 32 caracteres, " +
                "p. ej. `openssl rand -base64 48`).");

        if (Encoding.UTF8.GetByteCount(key) < MinimumKeyBytes)
            throw new InvalidOperationException(
                $"Jwt:Key es demasiado corta para HS256 ({Encoding.UTF8.GetByteCount(key)} bytes, " +
                $"mínimo {MinimumKeyBytes}). Genera una con `openssl rand -base64 48`.");

        // Un issuer en blanco produce tokens sin iss/aud y el propio API los
        // rechaza. Se normaliza al default en lugar de fallar al arrancar: el
        // valor vacío nunca es intencional.
        var issuer = Clean(read("Jwt:Issuer")) ?? DefaultIssuer;

        return new JwtSettings(key, issuer);
    }

    /// <summary>
    /// Parámetros con los que el API valida los tokens que emite.
    /// La audiencia se sigue igualando al issuer: el token es de uso propio.
    /// </summary>
    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Issuer,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
    };

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
