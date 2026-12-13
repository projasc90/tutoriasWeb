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

    /// <summary>
    /// Comisión fija de servicio (CRC) que se suma al total del estudiante; null = sin
    /// cargo (el checkout no muestra la fila). Es ingreso de la plataforma: no afecta
    /// la liquidación del tutor.
    /// </summary>
    public int? PlatformFeeCrc { get; init; }

    /// <summary>Descripción del cargo fijo que ve el estudiante (obligatoria si hay monto).</summary>
    public string? PlatformFeeDescription { get; init; }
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

    /// <summary>Comisión fija de servicio en colones (0-100000); null = sin cargo.</summary>
    public int? PlatformFeeCrc { get; init; }

    /// <summary>
    /// Descripción del cargo fijo (≤120). Obligatoria cuando <see cref="PlatformFeeCrc"/> es
    /// mayor que 0; vacía/null se ignora si no hay monto.
    /// </summary>
    public string? PlatformFeeDescription { get; init; }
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

    /// <summary>
    /// Texto por defecto del cargo fijo cuando el monto tiene descripción guardada
    /// en blanco (reservas y reglas anteriores al campo). Solo para presentación.
    /// </summary>
    public const string PlatformFeeDescription = "Comisión de servicio de la plataforma";

    /// <summary>Monto máximo de la comisión fija (₡100 000): corta errores de tipeo.</summary>
    public const int MaxPlatformFeeCrc = 100_000;

    /// <summary>Longitud máxima de la descripción del cargo fijo (columna varchar(120)).</summary>
    public const int MaxPlatformFeeDescriptionLength = 120;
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
    public const string InvalidFee = "BOOKING_RULES_INVALID_FEE";
    public const string InvalidFeeDescription = "BOOKING_RULES_INVALID_FEE_DESCRIPTION";
}
