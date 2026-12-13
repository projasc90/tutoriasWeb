using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;

namespace AuraLearn.Application.Services;

/// <summary>
/// Informe de ingresos de la plataforma: lo que la plataforma cobra por
/// <b>cargo fijo</b> (sumado al total del estudiante) y por <b>comisión
/// porcentual</b> (descontada del pago al tutor al completar la sesión).
///
/// Es un caso de uso de solo lectura: no recalcula ningún monto, solo junta y
/// agrupa lo que ya está congelado en las reservas y en el ledger. Si mañana el
/// Admin cambia el porcentaje o el cargo, el histórico sigue igual.
/// </summary>
public class PlatformRevenueService(IPlatformRevenueRepository repository)
{
    /// <summary>Ventana por defecto: meses hacia atrás contando el actual.</summary>
    public const int DefaultMonths = 6;

    /// <summary>Rango máximo consultable (3 años).</summary>
    public const int MaxMonths = 36;

    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    private static readonly TimeZoneInfo CostaRica =
        TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");

    /// <summary>
    /// Rango efectivo de la consulta: si el Admin no envía fechas, se muestran los
    /// últimos <see cref="DefaultMonths"/> meses (terminando hoy en hora de Costa
    /// Rica, que es la zona en la que el Admin lee los números).
    /// </summary>
    public static (DateOnly From, DateOnly To) ResolveRange(
        DateOnly? from, DateOnly? to, DateTime nowUtc)
    {
        var todayLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, CostaRica));
        var toDate = to ?? todayLocal;
        var fromDate = from ?? new DateOnly(toDate.Year, toDate.Month, 1).AddMonths(-(DefaultMonths - 1));
        return (fromDate, toDate);
    }

    /// <summary>Ingreso por cargo fijo o comisión reconocido en la ventana.</summary>
    public async Task<PlatformRevenueResult> GetAsync(
        DateOnly? from, DateOnly? to, int page, int pageSize, CancellationToken ct)
    {
        var (fromDate, toDate) = ResolveRange(from, to, DateTime.UtcNow);

        if (fromDate > toDate)
            return PlatformRevenueResult.Invalid();

        // Un rango absurdo (o un año mal tecleado) devuelve más de lo que la pantalla
        // puede leer y multiplica las filas del ledger: se rechaza en vez de paginar.
        if (fromDate < toDate.AddMonths(-MaxMonths))
            return PlatformRevenueResult.Invalid();

        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        // El rango es de fechas locales (el Admin piensa en días de Costa Rica); el
        // repositorio filtra por instantes UTC, así que se convierte a la ventana
        // [inicio del día from, inicio del día siguiente a to).
        var fromUtc = ToUtcStartOfDay(fromDate);
        var toUtc = ToUtcStartOfDay(toDate.AddDays(1));

        var fees = await repository.GetFeeIncomeAsync(fromUtc, toUtc, ct);
        var commissions = await repository.GetCommissionIncomeAsync(fromUtc, toUtc, ct);

        var movements = fees
            .Where(row => row.AmountCrc > 0)
            .Select(row => ToMovement(row, PlatformRevenueKinds.Fee))
            .Concat(commissions
                .Where(row => row.AmountCrc > 0)
                .Select(row => ToMovement(row, PlatformRevenueKinds.Commission)))
            .OrderByDescending(movement => movement.OccurredAt)
            .ThenBy(movement => movement.Kind, StringComparer.Ordinal)
            .ToList();

        var feeTotal = movements
            .Where(m => m.Kind == PlatformRevenueKinds.Fee)
            .Sum(m => m.AmountCrc);
        var commissionTotal = movements
            .Where(m => m.Kind == PlatformRevenueKinds.Commission)
            .Sum(m => m.AmountCrc);
        // Una misma reserva puede generar cargo fijo Y comisión: se cuenta una vez,
        // o el «valor de las sesiones» saldría inflado al doble.
        var salesTotal = movements
            .GroupBy(m => m.ReservationId)
            .Sum(group => group.Max(m => m.SessionPriceCrc));

        return PlatformRevenueResult.Ok(new PlatformRevenueDto(
            fromDate,
            toDate,
            feeTotal,
            commissionTotal,
            salesTotal,
            safePage,
            safePageSize,
            movements.Count,
            movements.Skip((safePage - 1) * safePageSize).Take(safePageSize).ToList(),
            GroupByMonth(movements),
            GroupByTutor(movements)));
    }

    /// <summary>Serie mensual completa (todos los meses del rango, aunque estén en 0).</summary>
    private static IReadOnlyList<PlatformRevenueMonthDto> GroupByMonth(
        IReadOnlyList<PlatformRevenueMovementDto> movements)
    {
        return movements
            .GroupBy(m => TimeZoneInfo.ConvertTimeFromUtc(ToUtcKind(m.OccurredAt), CostaRica).ToString("yyyy-MM"))
            .OrderByDescending(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PlatformRevenueMonthDto(
                group.Key,
                group.Where(m => m.Kind == PlatformRevenueKinds.Fee).Sum(m => m.AmountCrc),
                group.Where(m => m.Kind == PlatformRevenueKinds.Commission).Sum(m => m.AmountCrc)))
            .ToList();
    }

    /// <summary>Totales por tutor, del que más ingreso genera al que menos.</summary>
    private static IReadOnlyList<PlatformRevenueTutorDto> GroupByTutor(
        IReadOnlyList<PlatformRevenueMovementDto> movements)
    {
        return movements
            .GroupBy(m => m.TutorId)
            .Select(group => new PlatformRevenueTutorDto(
                group.Key,
                group.First().TutorName,
                group.Where(m => m.Kind == PlatformRevenueKinds.Fee).Sum(m => m.AmountCrc),
                group.Where(m => m.Kind == PlatformRevenueKinds.Commission).Sum(m => m.AmountCrc),
                group.Count()))
            .OrderByDescending(tutor => tutor.TotalCrc)
            .ThenBy(tutor => tutor.TutorName, StringComparer.CurrentCulture)
            .ToList();
    }

    private static PlatformRevenueMovementDto ToMovement(PlatformRevenueRow row, string kind) =>
        new(row.ReservationId, kind, ToUtcKind(row.OccurredAt), row.TutorId, row.TutorName,
            row.StudentName, row.SessionPriceCrc, row.AmountCrc);

    /// <summary>
    /// Npgsql devuelve <c>timestamp with time zone</c> como <see cref="DateTimeKind.Utc"/>;
    /// SQLite (tests) puede devolverlo sin especificar. Normalizar aquí evita que
    /// <see cref="TimeZoneInfo.ConvertTimeFromUtc"/> reste la hora local del servidor.
    /// </summary>
    private static DateTime ToUtcKind(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    /// <summary>Medianoche local de Costa Rica expresada en UTC.</summary>
    private static DateTime ToUtcStartOfDay(DateOnly date)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localMidnight, CostaRica);
    }
}

/// <summary>Resultado tipado del informe de ingresos.</summary>
public record PlatformRevenueResult(
    bool IsInvalid, string? ErrorCode = null, PlatformRevenueDto? Value = null)
{
    public static PlatformRevenueResult Ok(PlatformRevenueDto value) => new(false, null, value);

    public static PlatformRevenueResult Invalid() =>
        new(true, PlatformRevenueErrors.InvalidRange);
}
