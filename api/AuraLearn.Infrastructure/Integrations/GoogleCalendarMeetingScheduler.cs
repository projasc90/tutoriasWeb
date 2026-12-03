using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AuraLearn.Application.Interfaces;
using AuraLearn.Infrastructure.Configuration;

namespace AuraLearn.Infrastructure.Integrations;

/// <summary>
/// Agenda sesiones en Google Calendar creando la conferencia de Google Meet —
/// ADR-017. No existe SDK oficial de .NET y el contrato es REST simple, así que
/// se replica (mismo criterio que <c>VercelBlobFileStorage</c> con Blob): una
/// dependencia menos y el proveedor se puede cambiar implementando el puerto
/// <see cref="IMeetingScheduler"/>.
///
/// Autenticación: <b>cuenta de plataforma</b>. El refresh token obtenido una vez
/// con consentimiento OAuth se canjea por un access token de ~1 h, cacheado en
/// memoria y refrescado con margen. Así el usuario no conecta nada y el evento
/// se puede invitar por correo a tutor y estudiante.
///
/// El enlace NO se inventa: se crea con <c>conferenceData.createRequest</c> y se
/// lee de <c>conferenceData.entryPoints</c> (<c>entryPointType = video</c>). La
/// creación es asíncrona en Google, por eso se reintenta la lectura del evento.
/// </summary>
public sealed class GoogleCalendarMeetingScheduler : IMeetingScheduler, IDisposable
{
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string CalendarApiBase = "https://www.googleapis.com/calendar/v3";

    /// <summary>Google Meet como solución de conferencia (Calendar API v3).</summary>
    private const string ConferenceSolutionKeyType = "hangoutsMeet";

    /// <summary>Margen para no usar un token que expira a mitad de request.</summary>
    private static readonly TimeSpan TokenSafetyMargin = TimeSpan.FromSeconds(120);

    /// <summary>Intentos de lectura del evento mientras Google materializa la conferencia.</summary>
    private const int ConferencePollAttempts = 4;

    private readonly GoogleCalendarSettings _settings;
    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _accessTokenExpiresAt;

    public GoogleCalendarMeetingScheduler(
        GoogleCalendarSettings settings,
        HttpClient? httpClient = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        _ownsHttpClient = httpClient is null;
        _delay = delay ?? Task.Delay;
    }

    /// <summary>La instancia solo existe cuando hay credenciales (ver DI en Program.cs).</summary>
    public bool IsConfigured => true;

    public async Task<MeetingCreationResult> CreateEventAsync(
        MeetingRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            var accessToken = await GetAccessTokenAsync(ct);
            if (accessToken is null)
                return MeetingCreationResult.Failed("No se pudo obtener el access token de Google");

            var payload = BuildCreateEventPayload(request, request.RequestId());
            using var response = await SendEventInsertAsync(accessToken, payload, ct);

            if (!response.IsSuccessStatusCode)
                return MeetingCreationResult.Failed(await DescribeFailureAsync(response, ct));

            var created = await ParseJsonAsync(response, ct);
            var eventId = ReadString(created, "id");
            if (string.IsNullOrWhiteSpace(eventId))
                return MeetingCreationResult.Failed("Google no devolvió el id del evento");

            var joinUrl = ExtractJoinUrl(created?["conferenceData"]);
            if (joinUrl is null)
                joinUrl = await PollJoinUrlAsync(accessToken, eventId, ct);

            if (joinUrl is null)
                return MeetingCreationResult.Failed(
                    "El evento se creó pero Google no materializó la conferencia de Meet");

            return MeetingCreationResult.Ok(joinUrl, eventId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            // Best-effort: la confirmación del pago ya está persistida. El mensaje
            // se guarda en MeetSyncError (máx. 500) y nunca incluye credenciales.
            return MeetingCreationResult.Failed(Shorten($"{ex.GetType().Name}: {ex.Message}"));
        }
    }

    public async Task<MeetingDeletionResult> DeleteEventAsync(string eventId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(eventId))
            return MeetingDeletionResult.Ok();

        try
        {
            var accessToken = await GetAccessTokenAsync(ct);
            if (accessToken is null)
                return MeetingDeletionResult.Failed("No se pudo obtener el access token de Google");

            var url = $"{CalendarApiBase}/calendars/{Uri.EscapeDataString(_settings.CalendarId)}" +
                      $"/events/{Uri.EscapeDataString(eventId)}?sendUpdates=all";

            using var request = new HttpRequestMessage(HttpMethod.Delete, url);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _http.SendAsync(request, ct);

            // 404/410 = ya no existe: el objetivo (no dejar evento huérfano) se cumple.
            if (response.IsSuccessStatusCode ||
                response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                return MeetingDeletionResult.Ok();

            return MeetingDeletionResult.Failed(await DescribeFailureAsync(response, ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return MeetingDeletionResult.Failed(Shorten($"{ex.GetType().Name}: {ex.Message}"));
        }
    }

    // ── OAuth (refresh token → access token) ──────────────────────────

    /// <summary>
    /// Devuelve un access token válido, reutilizando el cacheado. El lock evita
    /// que peticiones concurrentes canjeen el refresh token a la vez.
    /// </summary>
    private async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        if (_accessToken is not null && DateTimeOffset.UtcNow < _accessTokenExpiresAt - TokenSafetyMargin)
            return _accessToken;

        await _tokenLock.WaitAsync(ct);
        try
        {
            if (_accessToken is not null && DateTimeOffset.UtcNow < _accessTokenExpiresAt - TokenSafetyMargin)
                return _accessToken;

            var form = new Dictionary<string, string>
            {
                ["client_id"] = _settings.ClientId,
                ["client_secret"] = _settings.ClientSecret,
                ["refresh_token"] = _settings.RefreshToken,
                ["grant_type"] = "refresh_token",
            };

            using var content = new FormUrlEncodedContent(form);
            using var response = await _http.PostAsync(TokenEndpoint, content, ct);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await ParseJsonAsync(response, ct);
            var token = ReadString(json, "access_token");
            if (string.IsNullOrWhiteSpace(token))
                return null;

            var expiresIn = ReadInt(json, "expires_in") ?? 3540;
            _accessToken = token;
            _accessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
            return _accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    // ── Calendar API ──────────────────────────────────────────────────

    private Task<HttpResponseMessage> SendEventInsertAsync(
        string accessToken, string payload, CancellationToken ct)
    {
        // conferenceDataVersion=1 autoriza a procesar conferenceData.createRequest;
        // sin ese parámetro Google ignora la conferencia. sendUpdates=all manda la
        // invitación por correo a los attendees.
        var url = $"{CalendarApiBase}/calendars/{Uri.EscapeDataString(_settings.CalendarId)}" +
                  "/events?conferenceDataVersion=1&sendUpdates=all";

        var message = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        return _http.SendAsync(message, ct);
    }

    /// <summary>
    /// Google crea la conferencia de forma asíncrona: la respuesta del insert
    /// puede traer <c>status = pending</c> y sin entryPoints. Se relee el evento
    /// unas pocas veces con backoff corto antes de rendirse.
    /// </summary>
    private async Task<string?> PollJoinUrlAsync(string accessToken, string eventId, CancellationToken ct)
    {
        var url = $"{CalendarApiBase}/calendars/{Uri.EscapeDataString(_settings.CalendarId)}" +
                  $"/events/{Uri.EscapeDataString(eventId)}?conferenceDataVersion=1";

        for (var attempt = 0; attempt < ConferencePollAttempts; attempt++)
        {
            await _delay(TimeSpan.FromMilliseconds(400 * (attempt + 1)), ct);

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                continue;

            var json = await ParseJsonAsync(response, ct);
            var joinUrl = ExtractJoinUrl(json?["conferenceData"]);
            if (joinUrl is not null)
                return joinUrl;
        }

        return null;
    }

    // ── Helpers puros (testeables sin red) ───────────────────────────

    /// <summary>Construye el body de <c>events.insert</c>. Fechas en UTC, zona IANA explícita.</summary>
    public static string BuildCreateEventPayload(MeetingRequest request, string requestId)
    {
        var attendees = new JsonArray();
        foreach (var attendee in request.Attendees)
        {
            var node = new JsonObject { ["email"] = attendee.Email };
            if (!string.IsNullOrWhiteSpace(attendee.DisplayName))
                node["displayName"] = attendee.DisplayName;
            attendees.Add(node);
        }

        var payload = new JsonObject
        {
            ["summary"] = request.Summary,
            ["description"] = request.Description,
            ["start"] = new JsonObject
            {
                ["dateTime"] = ToRfc3339Utc(request.StartUtc),
                ["timeZone"] = request.TimeZoneId,
            },
            ["end"] = new JsonObject
            {
                ["dateTime"] = ToRfc3339Utc(request.EndUtc),
                ["timeZone"] = request.TimeZoneId,
            },
            ["attendees"] = attendees,
            ["conferenceData"] = new JsonObject
            {
                ["createRequest"] = new JsonObject
                {
                    ["requestId"] = requestId,
                    ["conferenceSolutionKey"] = new JsonObject
                    {
                        ["type"] = ConferenceSolutionKeyType,
                    },
                },
            },
        };

        return payload.ToJsonString();
    }

    /// <summary>Primer entryPoint de video, que es el enlace que usa el usuario.</summary>
    public static string? ExtractJoinUrl(JsonNode? conferenceData)
    {
        if (conferenceData?["entryPoints"] is not JsonArray entryPoints)
            return null;

        foreach (var entryPoint in entryPoints)
        {
            if (ReadString(entryPoint, "entryPointType") != "video")
                continue;

            var uri = ReadString(entryPoint, "uri");
            if (!string.IsNullOrWhiteSpace(uri))
                return uri;
        }

        return null;
    }

    internal static string ToRfc3339Utc(DateTime value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static async Task<JsonNode?> ParseJsonAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        return string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body);
    }

    /// <summary>
    /// Mensaje de error acotado y sin secretos: código HTTP + <c>error.message</c>
    /// de Google cuando existe. Se guarda en <c>MeetSyncError</c> (máx. 500).
    /// </summary>
    private static async Task<string> DescribeFailureAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string? detail = null;
        try
        {
            var json = await ParseJsonAsync(response, ct);
            detail = ReadString(json?["error"], "message")
                     ?? ReadString(json?["error"], "status")
                     ?? ReadString(json, "error_description");
        }
        catch (JsonException)
        {
            // Cuerpo no-JSON (proxy, HTML de error): el código basta.
        }

        var status = $"{(int)response.StatusCode} {response.StatusCode}";
        return Shorten(detail is null ? $"Google Calendar: {status}" : $"Google Calendar: {status} — {detail}");
    }

    private static string? ReadString(JsonNode? node, string property)
    {
        if (node?[property] is not JsonValue value)
            return null;

        return value.TryGetValue<string>(out var text) ? text : value.ToString();
    }

    private static int? ReadInt(JsonNode? node, string property)
    {
        if (node?[property] is not JsonValue value)
            return null;

        if (value.TryGetValue<int>(out var number))
            return number;

        return value.TryGetValue<string>(out var text) && int.TryParse(text, out var parsed) ? parsed : null;
    }

    private static string Shorten(string message) =>
        message.Length <= 500 ? message : message[..500];

    public void Dispose()
    {
        _tokenLock.Dispose();
        if (_ownsHttpClient)
            _http.Dispose();
    }
}

/// <summary>
/// Implementación usada cuando no hay credenciales de Google Calendar. El API
/// arranca igual y las reservas se confirman sin enlace: el panel muestra el
/// aviso y el endpoint de reintento responde 503 <c>MEET_NOT_CONFIGURED</c>.
/// </summary>
public sealed class DisabledMeetingScheduler : IMeetingScheduler
{
    public bool IsConfigured => false;

    public Task<MeetingCreationResult> CreateEventAsync(MeetingRequest request, CancellationToken ct) =>
        Task.FromResult(MeetingCreationResult.Failed("GoogleCalendar no configurado"));

    public Task<MeetingDeletionResult> DeleteEventAsync(string eventId, CancellationToken ct) =>
        Task.FromResult(MeetingDeletionResult.Failed("GoogleCalendar no configurado"));
}

/// <summary>Deriva el <c>requestId</c> de la conferencia (idempotente por reserva).</summary>
internal static class MeetingRequestId
{
    public static string RequestId(this MeetingRequest request) =>
        $"tuthoras-{request.ReservationId:N}";
}
