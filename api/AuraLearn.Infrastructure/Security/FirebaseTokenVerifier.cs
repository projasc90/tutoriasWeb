using AuraLearn.Application.Interfaces;
using AuraLearn.Infrastructure.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AuraLearn.Infrastructure.Security;

/// <summary>
/// Verifica ID tokens de Firebase Auth contra el emisor OIDC del proyecto.
///
/// Un ID token de Firebase es un JWT RS256 con <c>iss</c> =
/// <c>https://securetoken.google.com/{projectId}</c>, <c>aud</c> = projectId y
/// <c>sub</c> = uid del usuario. La firma se valida con las llaves públicas que
/// publica Google; el <see cref="ConfigurationManager{T}"/> las cachea y las
/// refresca solo cuando aparece un <c>kid</c> desconocido (rotación de llaves).
///
/// La validación de claims/vigencia vive en <see cref="FirebaseIdTokenValidator"/>
/// (probado con llaves locales); esta clase solo resuelve las llaves del emisor.
/// </summary>
public sealed class FirebaseTokenVerifier : IExternalIdentityVerifier
{
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configuration;

    public FirebaseTokenVerifier(FirebaseSettings settings)
    {
        Settings = settings;
        var metadataAddress = $"{settings.Issuer}/.well-known/openid-configuration";
        _configuration = new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever { RequireHttps = true });
    }

    /// <summary>Proyecto Firebase cuyo emisor se acepta.</summary>
    public FirebaseSettings Settings { get; }

    public async Task<ExternalIdentity?> VerifyAsync(string idToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idToken))
            return null;

        try
        {
            var oidc = await _configuration.GetConfigurationAsync(ct);
            var parameters = FirebaseIdTokenValidator.CreateValidationParameters(Settings, oidc.SigningKeys);
            var result = await FirebaseIdTokenValidator.ValidateAsync(idToken, parameters);
            if (!result.IsSigningKeyNotFound)
                return result.Identity;

            // Google rotó las llaves y el kid del token no está en la caché: se
            // pide metadata fresca una vez y se reintenta. Sin esto, el login
            // fallaría para todos hasta que venciera el TTL de la configuración.
            _configuration.RequestRefresh();
            var refreshed = await _configuration.GetConfigurationAsync(ct);
            var retry = await FirebaseIdTokenValidator.ValidateAsync(
                idToken,
                FirebaseIdTokenValidator.CreateValidationParameters(Settings, refreshed.SigningKeys));
            return retry.Identity;
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException
            or OperationCanceledException or InvalidOperationException
            or Microsoft.IdentityModel.Tokens.SecurityTokenException)
        {
            // Metadata inaccesible o tiempo agotado: el caller responde 401. No se
            // filtra el motivo para no ayudar a un atacante.
            return null;
        }
    }
}
