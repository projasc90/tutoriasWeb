namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Configuración de Firebase Auth (proyecto de Google) resuelta y validada.
///
/// El backend NO confía en el ID token por venir del cliente: lo valida contra
/// las llaves públicas del emisor OIDC del proyecto Firebase
/// (<c>https://securetoken.google.com/{projectId}</c>). El <c>ProjectId</c> es la
/// audiencia (<c>aud</c>) esperada, así que un token de OTRO proyecto Firebase
/// —aunque esté bien firmado— se rechaza.
/// </summary>
public sealed record FirebaseSettings(string ProjectId)
{
    /// <summary>Variable de entorno / clave de configuración esperada.</summary>
    public const string ProjectIdVariable = "Firebase:ProjectId";

    /// <summary>Zona de Google donde certifican los ID tokens de Firebase.</summary>
    public const string GoogleSecureTokenHost = "https://securetoken.google.com";

    /// <summary>Emisor OIDC del proyecto (valor exacto del claim <c>iss</c>).</summary>
    public string Issuer => $"{GoogleSecureTokenHost}/{ProjectId}";

    /// <summary>
    /// Resuelve la configuración desde <c>Firebase:ProjectId</c>.
    /// <paramref name="read"/> abstrae el lector de configuración para poder
    /// probarlo sin arrancar la aplicación.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Falta el ProjectId o no tiene forma de identificador de proyecto Firebase
    /// (letras minúsculas, dígitos y guiones).
    /// </exception>
    public static FirebaseSettings Resolve(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        var projectId = read(ProjectIdVariable)?.Trim();
        if (string.IsNullOrWhiteSpace(projectId))
            throw new InvalidOperationException(
                "Firebase:ProjectId no configurado. Define la variable Firebase__ProjectId " +
                "con el ID del proyecto (p. ej. 'tuthoras').");

        if (!IsValidProjectId(projectId))
            throw new InvalidOperationException(
                $"Firebase:ProjectId '{projectId}' no es un ID de proyecto Firebase válido " +
                "(minúsculas, dígitos y guiones).");

        return new FirebaseSettings(projectId);
    }

    private static bool IsValidProjectId(string projectId) =>
        projectId.Length is > 0 and <= 64
        && projectId.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
}
