using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Services;

/// <summary>
/// Genera franjas horarias (slots) para un tutor dentro de un rango UTC.
///
/// Reglas:
/// - Horario de negocio Costa Rica: 08:00–20:00 hora local (14:00–02:00 UTC,
///   según TimeZoneInfo "America/Costa_Rica" con DST).
/// - Duración de cada slot: 1 hora.
/// - Hora de comida CR: 12:00–13:00 (se excluye).
/// - Rango futuro: no se generan slots en el pasado.
/// - Idempotente: la misma llamada al mismo rango devuelve la misma lista
///   (la desduplicación en BD la hace el índice único).
///
/// La zona CR se aplica aquí solo para calcular las horas locales;
/// en BD se almacena en UTC. Ver ADR-005.
/// </summary>
public static class SlotGenerationService
{
    /// <summary>Zona por defecto (horario de negocio CR) si el tutor no definió otra o es inválida.</summary>
    public const string DefaultTimeZoneId = "America/Costa_Rica";

    /// <summary>
    /// Ventana máxima (en días) que se puede generar o consultar por adelantado.
    /// Espejo del rango que valida <c>BookingRulesService</c> (1..56) y del default de
    /// <c>BookingRulesDefaults</c>. Existe como tope duro porque el endpoint de slots es
    /// anónimo y acepta <c>?to=</c> arbitrario: sin él, un rango hasta el año 3000
    /// materializa millones de slots en memoria.
    /// </summary>
    public const int MaxWindowDays = 56;

    private static readonly TimeZoneInfo CostaRicaZone =
        TimeZoneInfo.FindSystemTimeZoneById(DefaultTimeZoneId);

    /// <summary>Resuelve la zona horaria IANA del tutor (fallback CR si es inválida).</summary>
    public static TimeZoneInfo ResolveZone(string? timeZoneId) =>
        string.IsNullOrEmpty(timeZoneId) ? CostaRicaZone : SafeZone(timeZoneId);

    private static TimeZoneInfo SafeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return CostaRicaZone;
        }
        catch (InvalidTimeZoneException)
        {
            return CostaRicaZone;
        }
    }

    /// <summary>
    /// Genera slots con el horario de negocio por defecto (sin módulo de disponibilidad).
    /// No persiste; solo devuelve la lista de slots candidatos.
    /// La persistencia la hace SlotRepository.EnsureAheadInRangeAsync (vía SlotAvailabilityService).
    /// </summary>
    public static IReadOnlyList<Slot> GenerateSlots(Guid tutorId, DateTime fromUtc, DateTime toUtc) =>
        GenerateSlots(tutorId, fromUtc, toUtc, AvailabilityRules: null);

    /// <summary>
    /// Genera slots respetando las reglas semanales del tutor, su zona horaria
    /// y sus días de excepción. Cada franja es una ventana local [inicio, fin)
    /// en un día de la semana; los slots se generan hora a hora dentro de la
    /// franja. Sin reglas definidas, se usa el horario por defecto.
    /// Con WeeklyEnabled=false las franjas semanales no generan cupos.
    /// Las fechas de excepción (feriados/vacaciones) no generan cupos.
    /// </summary>
    public static IReadOnlyList<Slot> GenerateSlots(
        Guid tutorId, DateTime fromUtc, DateTime toUtc,
        IReadOnlyList<TutorAvailability>? AvailabilityRules,
        string? timeZoneId = null,
        IReadOnlyList<TutorAvailabilityException>? excepciones = null)
    {
        if (fromUtc >= toUtc)
            return [];

        var zone = ResolveZone(timeZoneId);
        var fechasBloqueadas = excepciones is { Count: > 0 }
            ? excepciones.Select(e => e.Date).ToHashSet()
            : new HashSet<DateOnly>();

        var slots = new List<Slot>();
        var nowUtc = DateTime.UtcNow;

        var dayLocal = TimeZoneInfo.ConvertTimeFromUtc(fromUtc, zone).Date;
        var endLocal = TimeZoneInfo.ConvertTimeFromUtc(toUtc, zone).Date;

        while (dayLocal < endLocal)
        {
            var weekday = (int)dayLocal.DayOfWeek;
            var dayDateOnly = DateOnly.FromDateTime(dayLocal);

            if (AvailabilityRules is { Count: > 0 })
            {
                // Toggle maestro: con el horario semanal deshabilitado no se
                // generan cupos (las excepciones son irrelevantes aquí).
                if (AvailabilityRules.All(r => !r.WeeklyEnabled))
                    return [];

                // Solo las franjas habilitadas del día; no recurrentes solo en
                // su fecha ancla; las fechas de excepción se bloquean.
                foreach (var franja in AvailabilityRules.Where(r =>
                    r.WeeklyEnabled &&
                    r.Weekday == weekday &&
                    (r.IsRecurring || r.AnchorDate == dayDateOnly) &&
                    !fechasBloqueadas.Contains(dayDateOnly)))
                {
                    if (franja.EndLocal <= franja.StartLocal)
                        continue; // franja inválida: ignorar

                    // Se recorre en MINUTOS enteros del día y no en TimeOnly: AddHours
                    // envuelve a las 24 h (23:00 + 1 h == 00:00), así que un bucle sobre
                    // TimeOnly con fin 23:00 nunca termina y llenaba la memoria hasta el
                    // OutOfMemoryException (ERR-BE-014). Con minutos el tope es el propio
                    // día, de modo que el desbordamiento es imposible por construcción.
                    var startMinute = (int)franja.StartLocal.ToTimeSpan().TotalMinutes;
                    var endMinute = (int)franja.EndLocal.ToTimeSpan().TotalMinutes;

                    for (var minute = startMinute; minute + 60 <= endMinute; minute += 60)
                    {
                        var slotStart = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute));

                        if (!TryConvertLocalToUtc(dayDateOnly.ToDateTime(slotStart), zone, out var startUtc))
                            continue; // hora inexistente (salto DST): no se inventa el cupo

                        // La duración es 1 h en UTC: convertir el fin por separado desde la
                        // hora local daría saltos de 0/2 h alrededor de un cambio de horario.
                        if (startUtc > nowUtc)
                            slots.Add(new Slot
                            {
                                Id = Guid.NewGuid(),
                                TutorId = tutorId,
                                StartAt = startUtc,
                                EndAt = startUtc.AddHours(1),
                            });
                    }
                }
            }
            else if (!fechasBloqueadas.Contains(dayDateOnly))
            {
                // Horario de negocio por defecto: 08:00–12:00 y 13:00–20:00
                for (int hour = 0; hour < 12; hour++)
                {
                    var slotStartCr = dayLocal.AddHours(8 + hour);
                    if (slotStartCr.Hour == 12)
                        continue; // hora de comida CR

                    if (!TryConvertLocalToUtc(slotStartCr, zone, out var startUtc))
                        continue; // hora inexistente (salto DST)

                    if (startUtc > nowUtc)
                        slots.Add(new Slot
                        {
                            Id = Guid.NewGuid(),
                            TutorId = tutorId,
                            StartAt = startUtc,
                            EndAt = startUtc.AddHours(1),
                        });
                }
            }

            dayLocal = dayLocal.AddDays(1);
        }

        return slots;
    }

    /// <summary>
    /// Indica si una hora local cae dentro de alguna franja habilitada del tutor.
    /// La purga de slots en <c>SlotRepository</c> usa este criterio para decidir si un
    /// slot existente dejó de estar en el horario.
    ///
    /// La comparación es en minutos enteros por el mismo motivo que la generación:
    /// <c>TimeOnly.AddHours</c> envuelve a las 24 h, así que un slot de 23:00 nunca se
    /// clasificaba como «fuera de franja» y no se purgaba.
    /// </summary>
    public static bool IsInsideAvailability(
        IReadOnlyList<TutorAvailability> franjas,
        int weekday,
        TimeOnly localTime,
        DateOnly localDate,
        bool isExceptionDay)
    {
        if (isExceptionDay)
            return false;

        var minute = (int)localTime.ToTimeSpan().TotalMinutes;

        return franjas.Any(f =>
            f.WeeklyEnabled &&
            f.Weekday == weekday &&
            (f.IsRecurring || f.AnchorDate == localDate) &&
            minute >= (int)f.StartLocal.ToTimeSpan().TotalMinutes &&
            minute + 60 <= (int)f.EndLocal.ToTimeSpan().TotalMinutes);
    }

    /// <summary>
    /// Convierte una hora local del tutor a UTC. Devuelve <c>false</c> cuando la hora no
    /// existe (salto de primavera por DST): <see cref="TimeZoneInfo.ConvertTimeToUtc(DateTime, TimeZoneInfo)"/>
    /// lanza <see cref="ArgumentException"/> en ese caso y tumbaría el catálogo público.
    /// Las horas ambiguas (otoño) se resuelven con el offset estándar, como hace el BCL.
    /// </summary>
    private static bool TryConvertLocalToUtc(DateTime local, TimeZoneInfo zone, out DateTime utc)
    {
        if (zone.IsInvalidTime(local))
        {
            utc = default;
            return false;
        }

        utc = TimeZoneInfo.ConvertTimeToUtc(local, zone);
        return true;
    }
}
