using System.Text.Json;

namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Credenciales y endpoint de Firebase Realtime Database, leídos de una service
/// account de Google.
///
/// El API necesita escribir el *grant* de la pizarra con permisos de
/// administrador (las *rules* solo aplican a clientes; el servidor las omite).
/// Para eso firma un JWT con la clave privada de la service account, lo canjea
/// por un access token OAuth y llama a la API REST de RTDB.
///
/// <para>
/// <b>Opcional a propósito:</b> sin la variable la integración queda apagada y el
/// endpoint de salas responde 503. Con configuración **parcial** lanza al arrancar
/// (ADR-024: no servir datos incorrectos en silencio).
/// </para>
/// </summary>
public sealed record FirebaseRealtimeDatabaseSettings(
    string DatabaseUrl,
    string ProjectId,
    string ClientEmail,
    string PrivateKeyPem,
    string TokenUri)
{
    /// <summary>JSON completo de la service account (una línea, con `\n` escapados).</summary>
    public const string ServiceAccountVariable = "Firebase:ServiceAccountJson";

    /// <summary>
    /// URL de la base. Opcional: si falta se deriva del <c>project_id</c> de la
    /// service account con el nombre por defecto de RTDB.
    /// </summary>
    public const string DatabaseUrlVariable = "Firebase:DatabaseUrl";

    private const string DefaultTokenUri = "https://oauth2.googleapis.com/token";

    /// <summary>
    /// Resuelve la configuración. Devuelve <c>null</c> si no hay service account
    /// (integración apagada). Lanza si el JSON es inválido o le faltan campos.
    /// </summary>
    public static FirebaseRealtimeDatabaseSettings? Resolve(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        var raw = read(ServiceAccountVariable)?.Trim();
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(raw);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"{ServiceAccountVariable} no es un JSON válido: {ex.Message}", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            var projectId = Required(root, "project_id");
            var clientEmail = Required(root, "client_email");
            var privateKey = NormalizePrivateKey(Required(root, "private_key"));

            if (!privateKey.Contains("BEGIN PRIVATE KEY", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"{ServiceAccountVariable} no trae una clave PEM (falta «BEGIN PRIVATE KEY»). " +
                    "Descarga el JSON completo desde Firebase → Configuración → Cuentas de servicio.");
            }

            var tokenUri = root.TryGetProperty("token_uri", out var tokenElement)
                           && !string.IsNullOrWhiteSpace(tokenElement.GetString())
                ? tokenElement.GetString()!.Trim()
                : DefaultTokenUri;

            var configuredUrl = read(DatabaseUrlVariable)?.Trim();
            var databaseUrl = string.IsNullOrWhiteSpace(configuredUrl)
                ? $"https://{projectId}-default-rtdb.firebaseio.com"
                : configuredUrl;

            // Sin barra final: todas las rutas se construyen concatenando "/path.json".
            databaseUrl = databaseUrl.TrimEnd('/');

            if (!Uri.TryCreate(databaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    $"{DatabaseUrlVariable} debe ser una URL https absoluta (valor actual: «{databaseUrl}»).");
            }

            return new FirebaseRealtimeDatabaseSettings(
                databaseUrl, projectId, clientEmail, privateKey, tokenUri);
        }
    }

    private static string Required(JsonElement root, string property) =>
        root.TryGetProperty(property, out var element) && !string.IsNullOrWhiteSpace(element.GetString())
            ? element.GetString()!.Trim()
            : throw new InvalidOperationException(
                $"{ServiceAccountVariable} no tiene «{property}». " +
                "Descarga el JSON completo desde Firebase → Configuración → Cuentas de servicio.");

    /// <summary>
    /// Repara el caso más común al pegar el JSON en una variable de entorno: la clave
    /// llega con **`\n` literales** (barra invertida + n) en lugar de saltos de línea
    /// reales, porque el JSON se escapó dos veces. `RSA.ImportFromPem` lo rechaza con
    /// un `ArgumentException` genérico y el síntoma en producción es
    /// `WHITEBOARD_STORE_UNAVAILABLE` sin más pistas.
    ///
    /// Un PEM real siempre tiene saltos de línea, así que convertir los literales es
    /// seguro: si el valor ya era correcto, no hay nada que reemplazar.
    /// </summary>
    private static string NormalizePrivateKey(string privateKey) =>
        privateKey.Contains("\\n", StringComparison.Ordinal)
            ? privateKey.Replace("\\n", "\n", StringComparison.Ordinal)
            : privateKey;
}
