using AuraLearn.Infrastructure.Configuration;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión de la configuración del canal de sesión (ADR-017): la integración
/// es opcional, pero <b>nunca</b> puede quedar a medias sin avisar. Un refresh
/// token sin ClientId en producción sería un fallo silencioso en cada sesión.
/// </summary>
public class GoogleCalendarSettingsTests
{
    private static Func<string, string?> Env(params (string Key, string? Value)[] values) =>
        name => values.FirstOrDefault(v => v.Key == name).Value;

    [Fact]
    public void Resolve_devuelve_null_si_no_hay_ninguna_variable()
    {
        Assert.Null(GoogleCalendarSettings.Resolve(Env()));
    }

    [Theory]
    [InlineData("GoogleCalendar:ClientId")]
    [InlineData("GoogleCalendar:ClientSecret")]
    [InlineData("GoogleCalendar:RefreshToken")]
    public void Resolve_lanza_si_falta_una_de_las_tres_credenciales(string missing)
    {
        var values = new (string Key, string? Value)[]
        {
            ("GoogleCalendar:ClientId", "client-id"),
            ("GoogleCalendar:ClientSecret", "client-secret"),
            ("GoogleCalendar:RefreshToken", "refresh-token"),
        };

        var ex = Assert.Throws<InvalidOperationException>(
            () => GoogleCalendarSettings.Resolve(Env(values.Where(v => v.Key != missing).ToArray())));

        Assert.Contains("parcialmente configurado", ex.Message);
    }

    [Fact]
    public void Resolve_completa_los_defaults_de_calendario_y_zona()
    {
        var settings = GoogleCalendarSettings.Resolve(Env(
            ("GoogleCalendar:ClientId", " client-id "),
            ("GoogleCalendar:ClientSecret", "client-secret"),
            ("GoogleCalendar:RefreshToken", "refresh-token")));

        Assert.NotNull(settings);
        Assert.Equal("client-id", settings!.ClientId);
        Assert.Equal("primary", settings.CalendarId);
        Assert.Equal("America/Costa_Rica", settings.TimeZoneId);
    }

    [Fact]
    public void Resolve_respeta_calendario_y_zona_explicitos()
    {
        var settings = GoogleCalendarSettings.Resolve(Env(
            ("GoogleCalendar:ClientId", "client-id"),
            ("GoogleCalendar:ClientSecret", "client-secret"),
            ("GoogleCalendar:RefreshToken", "refresh-token"),
            ("GoogleCalendar:CalendarId", "agenda@tuthoras.cr"),
            ("GoogleCalendar:TimeZone", "America/Mexico_City")));

        Assert.Equal("agenda@tuthoras.cr", settings!.CalendarId);
        Assert.Equal("America/Mexico_City", settings.TimeZoneId);
    }

    [Fact]
    public void Resolve_trata_las_variables_vacias_como_ausentes()
    {
        // Mismo gotcha que JWT (GOTCHA-018): una variable definida y vacía gana
        // sobre appsettings.json. Debe contar como "apagada", no como parcial.
        Assert.Null(GoogleCalendarSettings.Resolve(Env(
            ("GoogleCalendar:ClientId", ""),
            ("GoogleCalendar:ClientSecret", "   "),
            ("GoogleCalendar:RefreshToken", null))));
    }
}
