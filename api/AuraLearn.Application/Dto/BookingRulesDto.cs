namespace AuraLearn.Application.Dto;

/// <summary>
/// Reglas de reserva de la plataforma (contrato con el frontend). Cada regla
/// es opcional: null = el Admin no la definió (no se muestra en el portal y
/// la lógica usa el default de <see cref="BookingRulesDefaults"/>).
/// </summary>
public record BookingRulesDto(
    int? CancellationNoticeHours,
    int? PaymentWindowMinutes,
    int? SlotDurationMinutes,
    int? BookingHorizonDays,
    DateTime UpdatedAt)
{
    /// <summary>
    /// Comisión de la plataforma (porcentaje 0-50); null = sin definir (10 %).
    /// Va como propiedad para no romper las construcciones posicionales existentes.
    /// </summary>
    public int? PlatformCommissionPercent { get; init; }
}

/// <summary>Solicitud del Admin para definir las reglas (null = dejar sin definir).</summary>
public record UpdateBookingRulesRequest(
    int? CancellationNoticeHours,
    int? PaymentWindowMinutes,
    int? SlotDurationMinutes,
    int? BookingHorizonDays)
{
    /// <summary>Comisión de la plataforma en porcentaje entero (0-50); null = sin definir.</summary>
    public int? PlatformCommissionPercent { get; init; }
}

/// <summary>
/// Defaults de plataforma cuando una regla quedó sin definir (los valores
/// históricos del código: 12 h de anticipación, 60 min de ventana de pago,
/// slots de 60 min, horizonte de 14 días y 10 % de comisión).
/// </summary>
public static class BookingRulesDefaults
{
    public const int CancellationNoticeHours = 12;
    public const int PaymentWindowMinutes = 60;
    public const int SlotDurationMinutes = 60;
    public const int BookingHorizonDays = 14;
    public const int PlatformCommissionPercent = 10;
}

/// <summary>Códigos de error de las reglas de reserva.</summary>
public static class BookingRulesErrors
{
    public const string Invalid = "BOOKING_RULES_INVALID";
    public const string InvalidCancellationNotice = "BOOKING_RULES_INVALID_CANCELLATION_NOTICE";
    public const string InvalidPaymentWindow = "BOOKING_RULES_INVALID_PAYMENT_WINDOW";
    public const string InvalidSlotDuration = "BOOKING_RULES_INVALID_SLOT_DURATION";
    public const string InvalidHorizon = "BOOKING_RULES_INVALID_HORIZON";
    public const string InvalidCommission = "BOOKING_RULES_INVALID_COMMISSION";
}
