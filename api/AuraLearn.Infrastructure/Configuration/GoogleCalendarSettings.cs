namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Configuración de la cuenta de plataforma que organiza las sesiones en Google
/// Calendar/Meet (ADR-017).
///
/// El login de la app (Firebase) entrega un ID token, no un access token: no
/// permite agendar nada. Por eso el backend guarda un <b>refresh token</b> de
/// una cuenta dedicada (p. ej. agenda@tuthoras) obtenido una sola vez con
/// consentimiento OAuth, y acuña access tokens de corta vida bajo demanda.
///
/// La integración es <b>opcional</b>: sin configuración el API arranca igual y
/// las reservas simplemente no obtienen enlace (el endpoint de reintento
/// responde 503). Con configuración <b>parcial</b> el arranque falla, porque un
/// refresh token sin ClientId sería un error silencioso en producción.
/// </summary>
public sealed record GoogleCalendarSettings(
    string ClientId,
    string ClientSecret,
    string RefreshToken,
    string CalendarId,
    string TimeZoneId)
{
    public const string ClientIdKey = "GoogleCalendar:ClientId";
    public const string ClientSecretKey = "GoogleCalendar:ClientSecret";
    public const string RefreshTokenKey = "GoogleCalendar:RefreshToken";
    public const string CalendarIdKey = "GoogleCalendar:CalendarId";
    public const string TimeZoneKey = "GoogleCalendar:TimeZone";

    /// <summary>Zona de presentación por defecto (todas las franjas son CR, GOTCHA-005).</summary>
    public const string DefaultTimeZoneId = "America/Costa_Rica";

    public const string DefaultCalendarId = "primary";

    /// <summary>
    /// Resuelve la configuración. Devuelve <c>null</c> si no hay ninguna variable
    /// definida (integración deshabilitada) y lanza si la configuración es parcial.
    /// </summary>
    public static GoogleCalendarSettings? Resolve(Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(read);

        var clientId = Clean(read(ClientIdKey));
        var clientSecret = Clean(read(ClientSecretKey));
        var refreshToken = Clean(read(RefreshTokenKey));

        if (clientId is null && clientSecret is null && refreshToken is null)
            return null;

        if (clientId is null || clientSecret is null || refreshToken is null)
            throw new InvalidOperationException(
                "GoogleCalendar está parcialmente configurado. Define las tres variables " +
                "GoogleCalendar__ClientId, GoogleCalendar__ClientSecret y " +
                "GoogleCalendar__RefreshToken (o ninguna, para desactivar el canal de sesión).");

        return new GoogleCalendarSettings(
            clientId,
            clientSecret,
            refreshToken,
            Clean(read(CalendarIdKey)) ?? DefaultCalendarId,
            Clean(read(TimeZoneKey)) ?? DefaultTimeZoneId);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
