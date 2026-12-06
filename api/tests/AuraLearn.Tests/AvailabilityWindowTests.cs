using AuraLearn.Application.Interfaces;

namespace AuraLearn.Tests;

/// <summary>
/// Traducción del filtro de disponibilidad del directorio («Hoy», «Esta semana»,
/// «Fines de semana») a una ventana UTC concreta.
///
/// Nació de un bug real: la UI cambiaba el estado del filtro y el backend nunca
/// lo recibía, así que pulsar «Hoy» devolvía el directorio completo. Estos tests
/// fijan el comportamiento esperado, incluido el detalle de que las ventanas son
/// en hora de Costa Rica y no en UTC (a las 20:00 locales ya es el día siguiente
/// en UTC y «Hoy» debe seguir refiriéndose al día que el usuario ve).
/// </summary>
public class AvailabilityWindowTests
{
    // 2026-12-06 15:00 UTC = 09:00 en Costa Rica (UTC-6).
    private static readonly DateTime NoonUtc = new(2026, 12, 6, 15, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Cualquiera")]
    [InlineData("cualquiera")]
    [InlineData("ValorDesconocido")]
    public void TryCreate_sin_filtro_no_aplica(string? value)
    {
        var applies = AvailabilityWindow.TryCreate(value, NoonUtc, out _);

        Assert.False(applies);
    }

    [Fact]
    public void TryCreate_hoy_termina_en_la_medianoche_local_siguiente()
    {
        var applies = AvailabilityWindow.TryCreate("Hoy", NoonUtc, out var window);

        Assert.True(applies);
        // 2026-12-06 00:00 CR = 06:00 UTC; el día siguiente empieza 2026-12-07 06:00 UTC.
        Assert.Equal(NoonUtc, window.FromUtc);
        Assert.Equal(new DateTime(2026, 12, 7, 6, 0, 0, DateTimeKind.Utc), window.ToUtc);
    }

    [Fact]
    public void TryCreate_hoy_cerca_de_medianoche_local_usa_el_dia_local()
    {
        // 2026-12-07 03:00 UTC = 2026-12-06 21:00 en Costa Rica.
        var lateNightUtc = new DateTime(2026, 12, 7, 3, 0, 0, DateTimeKind.Utc);

        AvailabilityWindow.TryCreate("Hoy", lateNightUtc, out var window);

        // El fin de «hoy» sigue siendo 2026-12-07 06:00 UTC (medianoche del día 6 local),
        // no la medianoche del día 7 local.
        Assert.Equal(new DateTime(2026, 12, 7, 6, 0, 0, DateTimeKind.Utc), window.ToUtc);
    }

    [Fact]
    public void TryCreate_esta_semana_es_ventana_rodante_de_siete_dias()
    {
        AvailabilityWindow.TryCreate("Esta semana", NoonUtc, out var window);

        Assert.Equal(new DateTime(2026, 12, 13, 6, 0, 0, DateTimeKind.Utc), window.ToUtc);
        Assert.Equal(TimeSpan.FromDays(7), window.ToUtc - new DateTime(2026, 12, 6, 6, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void TryCreate_fines_de_semana_apunta_al_proximo_sabado()
    {
        // 2026-12-06 es domingo → el próximo sábado es el 12.
        AvailabilityWindow.TryCreate("Fines de semana", NoonUtc, out var window);

        Assert.Equal(new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc), window.ToUtc);
    }

    [Fact]
    public void TryCreate_fines_de_semana_en_sabado_incluye_ese_mismo_fin_de_semana()
    {
        // 2026-12-12 es sábado.
        var saturdayUtc = new DateTime(2026, 12, 12, 15, 0, 0, DateTimeKind.Utc);

        AvailabilityWindow.TryCreate("Fines de semana", saturdayUtc, out var window);

        // Hasta el lunes 14 a las 00:00 CR (06:00 UTC).
        Assert.Equal(new DateTime(2026, 12, 14, 6, 0, 0, DateTimeKind.Utc), window.ToUtc);
    }

    [Fact]
    public void TryCreate_es_case_insensitive()
    {
        Assert.True(AvailabilityWindow.TryCreate("HOY", NoonUtc, out _));
        Assert.True(AvailabilityWindow.TryCreate("esta semana", NoonUtc, out _));
        Assert.True(AvailabilityWindow.TryCreate("Fines De Semana", NoonUtc, out _));
    }
}
