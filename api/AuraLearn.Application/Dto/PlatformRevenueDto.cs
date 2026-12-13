namespace AuraLearn.Application.Dto;

/// <summary>Origen de un ingreso de la plataforma.</summary>
public static class PlatformRevenueKinds
{
    /// <summary>Cargo fijo de servicio: se cobra con el pago, una vez por compra.</summary>
    public const string Fee = "fee";

    /// <summary>Comisión porcentual: se reconoce al completar la sesión (neto del tutor).</summary>
    public const string Commission = "commission";
}

/// <summary>
/// Un movimiento de ingreso de la plataforma. El Admin lo usa para conciliar lo
/// cobrado con las reservas y las liquidaciones.
/// </summary>
/// <param name="ReservationId">Reserva origen (una fila por sesión o por bloque).</param>
/// <param name="Kind"><c>fee</c> o <c>commission</c>.</param>
/// <param name="OccurredAt">Momento del ingreso (UTC).</param>
/// <param name="TutorId">Tutor de la sesión.</param>
/// <param name="TutorName">Nombre del tutor.</param>
/// <param name="StudentName">Estudiante que pagó.</param>
/// <param name="SessionPriceCrc">Precio del tutor (sin el cargo fijo).</param>
/// <param name="AmountCrc">Monto que se queda la plataforma.</param>
public record PlatformRevenueMovementDto(
    Guid ReservationId,
    string Kind,
    DateTime OccurredAt,
    Guid TutorId,
    string TutorName,
    string StudentName,
    int SessionPriceCrc,
    int AmountCrc);

/// <summary>Ingresos agrupados por mes (hora de Costa Rica).</summary>
/// <param name="Month">Mes en formato <c>yyyy-MM</c>.</param>
public record PlatformRevenueMonthDto(string Month, int FeeCrc, int CommissionCrc)
{
    /// <summary>Total del mes (cargo fijo + comisión).</summary>
    public int TotalCrc => FeeCrc + CommissionCrc;
}

/// <summary>Ingresos agrupados por tutor.</summary>
public record PlatformRevenueTutorDto(
    Guid TutorId, string TutorName, int FeeCrc, int CommissionCrc, int MovementCount)
{
    /// <summary>Total generado por ese tutor (cargo fijo + comisión).</summary>
    public int TotalCrc => FeeCrc + CommissionCrc;
}

/// <summary>
/// Informe de ingresos de la plataforma (solo Admin). Todo en colones: no se
/// convierten monedas porque la plataforma cobra únicamente en CRC (ADR-014).
/// </summary>
/// <param name="From">Primer día del rango consultado (hora CR).</param>
/// <param name="To">Último día del rango consultado (hora CR, inclusivo).</param>
/// <param name="FeeRevenueCrc">Total de cargos fijos cobrados.</param>
/// <param name="CommissionRevenueCrc">Total de comisiones porcentuales.</param>
/// <param name="TutorSalesCrc">Precio de las sesiones que originaron esos ingresos (cada reserva una vez).</param>
/// <param name="Page">Página de movimientos (1-based).</param>
/// <param name="PageSize">Tamaño de página de movimientos.</param>
/// <param name="TotalCount">Movimientos totales del rango (para paginar).</param>
/// <param name="Items">Movimientos de la página actual, del más reciente al más antiguo.</param>
/// <param name="Months">Serie mensual del rango completo.</param>
/// <param name="Tutors">Totales por tutor del rango completo.</param>
public record PlatformRevenueDto(
    DateOnly From,
    DateOnly To,
    int FeeRevenueCrc,
    int CommissionRevenueCrc,
    int TutorSalesCrc,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<PlatformRevenueMovementDto> Items,
    IReadOnlyList<PlatformRevenueMonthDto> Months,
    IReadOnlyList<PlatformRevenueTutorDto> Tutors)
{
    /// <summary>Ingreso total de la plataforma en el rango (cargo fijo + comisión).</summary>
    public int TotalRevenueCrc => FeeRevenueCrc + CommissionRevenueCrc;
}

/// <summary>Códigos de error del informe de ingresos.</summary>
public static class PlatformRevenueErrors
{
    public const string InvalidRange = "REVENUE_INVALID_RANGE";
}
