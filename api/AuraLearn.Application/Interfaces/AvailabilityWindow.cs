namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Traduce el filtro de disponibilidad del directorio a una ventana UTC.
///
/// Existe porque el valor llega como texto de la UI («Hoy», «Esta semana»,
/// «Fines de semana») y convertirlo en cada capa acabó con un filtro que no
/// filtraba nada: la UI cambiaba el estado y el backend nunca lo recibía.
///
/// Las ventanas se calculan en hora de Costa Rica (donde viven los estudiantes),
/// no en UTC: a las 20:00 hora local de un 5 de diciembre ya es 6 de diciembre
/// en UTC, y «Hoy» debe seguir refiriéndose al día que el usuario ve en pantalla.
///
/// Vive en Application (no en Infrastructure) porque es una especificación del
/// criterio de búsqueda: el repositorio la consume y el validador la usa para
/// rechazar valores desconocidos.
/// </summary>
public static class AvailabilityWindow
{
    /// <summary>Valor sin filtro de la UI; también se acepta null/vacío.</summary>
    public const string Any = "Cualquiera";

    public const string Today = "Hoy";
    public const string ThisWeek = "Esta semana";
    public const string Weekends = "Fines de semana";

    /// <summary>Todos los valores admitidos, en el orden de la UI.</summary>
    public static readonly string[] All = [Any, Today, ThisWeek, Weekends];

    private static readonly TimeZoneInfo CostaRica =
        TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");

    /// <summary>
    /// Devuelve <c>true</c> y la ventana cuando el valor exige filtrar.
    /// <c>false</c> = sin filtro (valor desconocido o «Cualquiera»): se prefiere
    /// no filtrar a devolver un directorio vacío por un typo.
    /// </summary>
    public static bool TryCreate(string? availability, DateTime nowUtc, out (DateTime FromUtc, DateTime ToUtc) window)
    {
        window = default;

        if (string.IsNullOrWhiteSpace(availability))
            return false;

        var value = availability.Trim();
        if (value.Equals(Any, StringComparison.OrdinalIgnoreCase))
            return false;

        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, CostaRica);
        var todayLocal = DateOnly.FromDateTime(nowLocal);

        if (value.Equals(Today, StringComparison.OrdinalIgnoreCase))
        {
            // Solo el resto del día: un slot de las 08:00 cuando son las 15:00
            // no es «disponible hoy» para nadie.
            window = (nowUtc, ToUtc(todayLocal.AddDays(1)));
            return true;
        }

        if (value.Equals(ThisWeek, StringComparison.OrdinalIgnoreCase))
        {
            // Ventana rodante de 7 días, no «semana calendario»: el usuario que
            // filtra un jueves espera ver el fin de semana, no quedarse sin
            // resultados porque la semana ISO cierra el domingo.
            window = (nowUtc, ToUtc(todayLocal.AddDays(7)));
            return true;
        }

        if (value.Equals(Weekends, StringComparison.OrdinalIgnoreCase))
        {
            window = NextWeekendWindow(todayLocal, nowUtc);
            return true;
        }

        return false;
    }

    private static (DateTime FromUtc, DateTime ToUtc) NextWeekendWindow(DateOnly todayLocal, DateTime nowUtc)
    {
        // Próximo sábado (incluye el de hoy si aún no terminó).
        var daysUntilSaturday = ((int)DayOfWeek.Saturday - (int)todayLocal.DayOfWeek + 7) % 7;
        var saturday = todayLocal.AddDays(daysUntilSaturday);

        return (nowUtc, ToUtc(saturday.AddDays(2)));
    }

    /// <summary>Medianoche local de <paramref name="localDate"/> expresada en UTC.</summary>
    private static DateTime ToUtc(DateOnly localDate) =>
        TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified),
            CostaRica);
}
