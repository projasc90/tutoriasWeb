using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AuraLearn.Application.Interfaces;
using AuraLearn.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace AuraLearn.Infrastructure.Integrations;

/// <summary>
/// Implementación de <see cref="IWhiteboardRoomStore"/> sobre la API REST de
/// Firebase Realtime Database.
///
/// <b>Sin SDK ni paquetes nuevos:</b> no existe cliente oficial de RTDB para .NET,
/// así que se replica lo mínimo —firmar un JWT de service account, canjearlo por un
/// access token OAuth y escribir con <c>PUT</c>— tal como
/// <c>VercelBlobFileStorage</c> replica la REST de Blob (ADR-009).
///
/// El access token se cachea ~55 min (caduca a los 60) para no firmar un JWT por
/// cada trazo: `finalize` y la apertura de salas son las únicas llamadas.
/// </summary>
public sealed class FirebaseRealtimeDatabaseClient : IWhiteboardRoomStore, IDisposable
{
    /// <summary>
    /// Scopes que exige la REST de Realtime Database.
    ///
    /// ⚠️ Son **dos**. La documentación de «REST API authentication» lista
    /// `userinfo.email` y `firebase.database` como *required scopes*; pedir solo el
    /// segundo hace que el canje devuelva un token sin permiso y el `PUT` responda
    /// 401 — que en el endpoint se ve como `WHITEBOARD_STORE_UNAVAILABLE` sin más.
    /// </summary>
    private const string DatabaseScopes =
        "https://www.googleapis.com/auth/firebase.database " +
        "https://www.googleapis.com/auth/userinfo.email";

    /// <summary>Se pide una hora y se descarta cinco minutos antes para evitar carreras.</summary>
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(55);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;
    private readonly FirebaseRealtimeDatabaseSettings? _settings;
    private readonly ILogger? _logger;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    private string? _cachedToken;
    private DateTime _cachedTokenExpiresAtUtc;

    /// <param name="settings">
    /// Null cuando la integración está apagada (sin service account): el cliente
    /// existe para que el contenedor de DI no cambie, pero <see cref="IsConfigured"/>
    /// es false y los métodos son no-op.
    /// </param>
    /// <param name="logger">
    /// Opcional. Sin él, un fallo del transporte se traduce en un
    /// `WHITEBOARD_STORE_UNAVAILABLE` que el operador no puede diagnosticar: la
    /// causa (clave PEM inválida, canje OAuth rechazado, `PUT` con 401…) solo existe
    /// en el proceso. Con logger queda en el log estructurado del contenedor.
    /// </param>
    public FirebaseRealtimeDatabaseClient(
        FirebaseRealtimeDatabaseSettings? settings,
        HttpClient? httpClient = null,
        ILogger? logger = null)
    {
        _settings = settings;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _ownsHttpClient = httpClient is null;
        _logger = logger;
    }

    public bool IsConfigured => _settings is not null;

    public string? DatabaseUrl => _settings?.DatabaseUrl;

    public async Task<bool> SaveGrantAsync(WhiteboardRoomGrant grant, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(grant);

        // Los nombres deben coincidir con `firebase/database.rules.json`.
        //
        // `participants` es un **mapa uid→true**, no un array: en RTDB un array se
        // guarda como {"0":..., "1":...} y las reglas tendrían que recorrerlo por
        // índice. Con un mapa, la regla es una sola expresión:
        //   data.child('participants').child(auth.uid).exists()
        var payload = new
        {
            reservationId = grant.ReservationId.ToString(),
            participants = grant.Participants.ToDictionary(uid => uid, _ => true),
            tutorUid = grant.TutorUid,
            // Milisegundos: es lo que las *rules* comparan contra `now`.
            expiresAt = grant.ExpiresAtMillis,
            status = grant.Status,
            createdAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

        return await PutAsync($"whiteboard_rooms/{grant.RoomId}", payload, ct);
    }

    public Task MarkClosedAsync(string roomId, CancellationToken ct) =>
        PutAsync($"whiteboard_rooms/{roomId}/status", WhiteboardRoomGrant.ClosedStatus, ct);

    public async Task<string?> ProbeAsync(CancellationToken ct)
    {
        if (_settings is null)
            return "NO_CONFIG";

        // 1. ¿La clave privada se puede importar?
        var assertion = CreateAssertion(_settings);
        if (assertion is null)
            return "KEY_NOT_PEM";

        // 2. ¿Google emite el access token? (scopes y reloj del servidor)
        var token = await GetAccessTokenAsync(ct);
        if (token is null)
            return "OAUTH_REJECTED";

        // 3. ¿La base acepta una escritura con credenciales de administrador?
        var ok = await PutAsync("diagnostics/probe", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), ct);

        return ok ? null : "WRITE_REJECTED";
    }

    /// <summary>
    /// Borra las salas vencidas. Primero lee **todos** los *grants* de una vez: son
    /// pequeños (un mapa de participantes y cuatro campos), así que una lectura por
    /// barrido es más barata que una consulta por sala.
    /// </summary>
    public async Task<int> PurgeExpiredAsync(CancellationToken ct)
    {
        if (_settings is null)
            return 0;

        var grants = await GetAsync<Dictionary<string, GrantSnapshot>>("whiteboard_rooms", ct);
        if (grants is null || grants.Count == 0)
            return 0;

        var nowMillis = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var purged = 0;

        foreach (var (roomId, grant) in grants)
        {
            // Sin `expiresAt` legible no se borra: es preferible dejar basura a
            // eliminar una sala viva. Y sin `reservationId` tampoco, por la misma
            // razón (un grant a medio escribir).
            if (grant.ExpiresAt is not { } expiresAt || expiresAt > nowMillis)
                continue;

            if (string.IsNullOrWhiteSpace(grant.ReservationId))
                continue;

            // El grant primero: si se borrara el contenido y fallara el grant, la
            // sala seguiría «abierta» apuntando a un nodo vacío y el cliente
            // dibujaría sin persistir nada.
            if (!await DeleteAsync($"whiteboard_rooms/{roomId}", ct))
                continue;

            await DeleteAsync($"whiteboard/{roomId}", ct);
            purged++;
        }

        return purged;
    }

    /// <summary>Forma parcial del *grant* que necesita la purga.</summary>
    private sealed record GrantSnapshot(
        [property: JsonPropertyName("reservationId")] string? ReservationId,
        [property: JsonPropertyName("expiresAt")] long? ExpiresAt);

    private async Task<T?> GetAsync<T>(string path, CancellationToken ct)
        where T : class
    {
        if (_settings is null)
            return null;

        try
        {
            var token = await GetAccessTokenAsync(ct);
            if (token is null)
                return null;

            using var request = new HttpRequestMessage(HttpMethod.Get, $"{_settings.DatabaseUrl}/{path}.json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger?.LogWarning(
                    "RTDB rechazó la lectura de {Path}: {Status} {Body}",
                    path, (int)response.StatusCode, Truncate(body, 300));
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException)
        {
            _logger?.LogWarning(ex, "Fallo al leer {Path} del transporte de la pizarra", path);
            return null;
        }
    }

    private async Task<bool> DeleteAsync(string path, CancellationToken ct)
    {
        if (_settings is null)
            return false;

        try
        {
            var token = await GetAccessTokenAsync(ct);
            if (token is null)
                return false;

            using var request = new HttpRequestMessage(HttpMethod.Delete, $"{_settings.DatabaseUrl}/{path}.json");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger?.LogWarning(
                    "RTDB rechazó el borrado de {Path}: {Status} {Body}",
                    path, (int)response.StatusCode, Truncate(body, 300));
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            _logger?.LogWarning(ex, "Fallo de red al borrar {Path} del transporte de la pizarra", path);
            return false;
        }
    }

    private async Task<bool> PutAsync(string path, object payload, CancellationToken ct)
    {
        if (_settings is null)
            return false;

        try
        {
            var token = await GetAccessTokenAsync(ct);
            if (token is null)
                return false;

            var url = $"{_settings.DatabaseUrl}/{path}.json";
            using var request = new HttpRequestMessage(HttpMethod.Put, url)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json"),
            };

            // RTDB acepta el access token como query (`?access_token=`) o cabecera
            // Bearer; se usa la cabecera para no dejar el token en logs de URL.
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                // El cuerpo de RTDB explica el motivo («Permission denied», «Invalid
                // credential»…). Sin esto, un 401 del transporte es indistinguible de
                // una base inexistente y el operador solo ve STORE_UNAVAILABLE.
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger?.LogWarning(
                    "RTDB rechazó la escritura en {Path}: {Status} {Body}",
                    path, (int)response.StatusCode, Truncate(body, 300));
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // Un fallo del transporte no debe tumbar la petición con un 500 opaco:
            // el endpoint responde 422 WHITEBOARD_STORE_UNAVAILABLE y el usuario ve
            // un mensaje accionable. La pizarra es aditiva, no crítica.
            _logger?.LogWarning(ex, "Fallo de red al escribir el grant de la pizarra en {Path}", path);
            return false;
        }
    }

    /// <summary>Recorta cuerpos largos para no inundar el log con HTML de error.</summary>
    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max] + "…";

    /// <summary>
    /// Devuelve un access token válido, reutilizando el cacheado si aún sirve.
    /// Devuelve null si el canje falla: quien llama decide (el endpoint responde
    /// 422 con un código propio, no un 500 opaco).
    /// </summary>
    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        if (_settings is null)
            return null;

        if (_cachedToken is not null && DateTime.UtcNow < _cachedTokenExpiresAtUtc)
            return _cachedToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            // Otra llamada pudo refrescar mientras se esperaba el lock.
            if (_cachedToken is not null && DateTime.UtcNow < _cachedTokenExpiresAtUtc)
                return _cachedToken;

            var assertion = CreateAssertion(_settings);
            if (assertion is null)
                return null;

            using var request = new HttpRequestMessage(HttpMethod.Post, _settings.TokenUri)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                    ["assertion"] = assertion,
                }),
            };

            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger?.LogWarning(
                    "canje OAuth de la service account rechazado: {Status} {Body}",
                    (int)response.StatusCode, Truncate(body, 300));
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            if (!document.RootElement.TryGetProperty("access_token", out var tokenElement))
                return null;

            var token = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(token))
                return null;

            _cachedToken = token;
            _cachedTokenExpiresAtUtc = DateTime.UtcNow.Add(TokenLifetime);
            return token;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Red caída o respuesta ilegible: se trata como «no configurado ahora».
            return null;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    /// <summary>
    /// Firma el JWT que Google acepta para canjear por un access token de service
    /// account (flujo «JWT bearer»). Sin clave válida devuelve null.
    /// </summary>
    private string? CreateAssertion(FirebaseRealtimeDatabaseSettings settings)
    {
        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(settings.PrivateKeyPem);

            var now = DateTime.UtcNow;
            var credentials = new SigningCredentials(
                new RsaSecurityKey(rsa) { KeyId = null }, SecurityAlgorithms.RsaSha256);

            var token = new JwtSecurityToken(
                issuer: settings.ClientEmail,
                audience: settings.TokenUri,
                claims:
                [
                    new System.Security.Claims.Claim("scope", DatabaseScopes),
                    // `JwtSecurityToken` emite `nbf`/`exp` pero **no** `iat`. El flujo
                    // «JWT bearer» de Google espera las tres; sin `iat` el canje puede
                    // rechazarse por «token must be short-lived».
                    new System.Security.Claims.Claim(
                        "iat",
                        new DateTimeOffset(now).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
                ],
                notBefore: now,
                expires: now.AddMinutes(60),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException or FormatException)
        {
            // `RSA.ImportFromPem` lanza ArgumentException (no CryptographicException)
            // cuando la clave no es PEM válida — típico al pegar el JSON de la service
            // account con los `\n` doblemente escapados. Sin este catch la excepción
            // subía como 500 sin explicar nada; ahora el endpoint responde 503 con un
            // código que se puede buscar.
            _logger?.LogError(ex,
                "La clave privada de {Variable} no es un PEM válido. " +
                "¿Se pegó el JSON con los saltos de línea doblemente escapados?",
                FirebaseRealtimeDatabaseSettings.ServiceAccountVariable);
            return null;
        }
    }

    public void Dispose()
    {
        _tokenLock.Dispose();
        if (_ownsHttpClient)
            _http.Dispose();
    }
}
