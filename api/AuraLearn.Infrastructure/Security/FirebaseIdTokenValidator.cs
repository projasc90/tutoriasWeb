using System.Security.Claims;
using AuraLearn.Application.Interfaces;
using AuraLearn.Infrastructure.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuraLearn.Infrastructure.Security;

/// <summary>
/// Núcleo de validación de un ID token de Firebase, separado del descubrimiento
/// OIDC para poder probarlo con llaves locales (el verifier en producción le
/// pasa las llaves públicas reales del proyecto).
/// </summary>
public static class FirebaseIdTokenValidator
{
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";
    private const string NameClaim = "name";
    private const string PictureClaim = "picture";

    /// <summary>
    /// Longitud máxima admitida para la foto de Google: coincide con
    /// <c>users.photo_url</c>. Las URLs de Google son cortas; un valor mayor
    /// indica un token manipulado o un proveedor inesperado.
    /// </summary>
    private const int MaxPhotoUrlLength = 500;

    /// <summary>
    /// Parámetros con los que se acepta un token de este proyecto. Se exige
    /// emisor, audiencia, vigencia, firma válida y algoritmo RS256 (evita la
    /// confusión de algoritmos HS256/RS256). La tolerancia de reloj es corta:
    /// los ID tokens de Firebase ya viven una hora.
    /// </summary>
    public static TokenValidationParameters CreateValidationParameters(
        FirebaseSettings settings,
        IEnumerable<SecurityKey> signingKeys) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = settings.Issuer,
        ValidateAudience = true,
        ValidAudience = settings.ProjectId,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKeys = signingKeys,
        ClockSkew = TimeSpan.FromMinutes(2),
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        NameClaimType = NameClaim,
        // El kid identifica la llave: si no está en el JWKS se lanza
        // SecurityTokenSignatureKeyNotFoundException (señal de rotación) en vez
        // de probar todas y devolver un error de firma indistinguible.
        TryAllIssuerSigningKeys = false,
    };

    /// <summary>
    /// Valida el token y clasifica el resultado. <see cref="IdTokenValidation.SigningKeyNotFound"/>
    /// es un caso propio: el <c>kid</c> del token no está entre las llaves
    /// conocidas (rotación), y el llamador debe refrescar el JWKS y reintentar.
    /// </summary>
    public static async Task<IdTokenValidation> ValidateAsync(
        string idToken,
        TokenValidationParameters parameters)
    {
        if (string.IsNullOrWhiteSpace(idToken))
            return IdTokenValidation.Invalid();

        try
        {
            var result = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, parameters);
            if (!result.IsValid)
            {
                // El handler no lanza: expone la causa en Exception. La clave
                // desconocida no es "token inválido", es "llaves a refrescar".
                return IsSigningKeyNotFound(result.Exception)
                    ? IdTokenValidation.SigningKeyNotFound()
                    : IdTokenValidation.Invalid();
            }

            var identity = ToIdentity(result.ClaimsIdentity);
            return identity is null ? IdTokenValidation.Invalid() : IdTokenValidation.Valid(identity);
        }
        catch (SecurityTokenSignatureKeyNotFoundException)
        {
            return IdTokenValidation.SigningKeyNotFound();
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return IdTokenValidation.Invalid();
        }
    }

    private static bool IsSigningKeyNotFound(Exception? exception) => exception switch
    {
        null => false,
        SecurityTokenSignatureKeyNotFoundException => true,
        AggregateException aggregate => aggregate.InnerExceptions.Any(IsSigningKeyNotFound),
        _ => IsSigningKeyNotFound(exception.InnerException),
    };

    private static ExternalIdentity? ToIdentity(ClaimsIdentity identity)
    {
        // El handler mapea "sub" a ClaimTypes.NameIdentifier según
        // MapInboundClaims; se consultan ambos nombres.
        var subject = identity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = identity.FindFirst(EmailClaim)?.Value;
        var emailVerified = identity.FindFirst(EmailVerifiedClaim)?.Value;

        // Firebase serializa email_verified como booleano, pero el handler puede
        // exponerlo como "True"/"true". Solo un valor explícitamente verdadero
        // habilita vincular cuentas por email.
        if (string.IsNullOrWhiteSpace(subject)
            || string.IsNullOrWhiteSpace(email)
            || !bool.TryParse(emailVerified, out var verified) || !verified)
        {
            return null;
        }

        var fullName = identity.FindFirst(NameClaim)?.Value;
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = email.Split('@')[0];

        return new ExternalIdentity(
            subject,
            email,
            fullName.Trim(),
            SanitizePhotoUrl(identity.FindFirst(PictureClaim)?.Value));
    }

    /// <summary>
    /// Solo se persisten URLs absolutas http/https de longitud razonable: el
    /// claim viaja en un token verificado, pero se defiende de valores raros
    /// (<c>data:</c>, <c>javascript:</c>, vacíos o gigantes) que la UI acabaría
    /// inyectando en un <c>src</c>.
    /// </summary>
    private static string? SanitizePhotoUrl(string? picture)
    {
        if (string.IsNullOrWhiteSpace(picture)) return null;

        var trimmed = picture.Trim();
        if (trimmed.Length > MaxPhotoUrlLength) return null;

        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? trimmed
                : null;
    }
}

/// <summary>Resultado de validar un ID token: identidad, inválido o llave desconocida.</summary>
public sealed record IdTokenValidation(ExternalIdentity? Identity, bool IsSigningKeyNotFound)
{
    public bool IsValid => Identity is not null;

    public static IdTokenValidation Valid(ExternalIdentity identity) => new(identity, false);
    public static IdTokenValidation Invalid() => new(null, false);
    public static IdTokenValidation SigningKeyNotFound() => new(null, true);
}
