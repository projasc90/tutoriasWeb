namespace AuraLearn.Domain.Entities;

/// <summary>
/// Reglas de reserva de la plataforma (fila única, definidas por el Admin).
/// Cada regla es opcional (null = sin definir): los servicios usan su valor por
/// defecto (<c>BookingRulesDefaults</c> en Application) y el portal del tutor no
/// muestra la tarjeta correspondiente.
/// </summary>
public class BookingRules
{
    /// <summary>Id fijo de la fila única (singleton de configuración).</summary>
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public Guid Id { get; set; } = SingletonId;

    /// <summary>
    /// Anticipación mínima (horas) para que el estudiante cancele con crédito al
    /// monedero. null = sin definir (fallback 12 h).
    /// </summary>
    public int? CancellationNoticeHours { get; set; }

    /// <summary>
    /// Ventana para subir el comprobante SINPE (minutos desde la creación de la
    /// reserva). null = sin definir (fallback 60 min).
    /// </summary>
    public int? PaymentWindowMinutes { get; set; }

    /// <summary>
    /// Duración de los slots (minutos). Configuración declarativa: la generación
    /// sigue fijada a 60 min (acoplada a la granularidad de franjas e índices).
    /// null = sin definir (fallback 60 min).
    /// </summary>
    public int? SlotDurationMinutes { get; set; }

    /// <summary>
    /// Horizonte máximo de reserva (días) para la generación ensure-ahead de
    /// slots. null = sin definir (fallback 14 días).
    /// </summary>
    public int? BookingHorizonDays { get; set; }

    /// <summary>
    /// Comisión de la plataforma sobre cada sesión (porcentaje entero 0-50).
    /// Se descuenta del pago al tutor al completar la sesión; null = sin definir
    /// (fallback 10 %). Las sesiones ya completadas conservan el neto con el que
    /// se acreditaron: la comisión nunca se recalcula retroactivamente.
    /// </summary>
    public int? PlatformCommissionPercent { get; set; }

    /// <summary>
    /// Comisión fija de servicio que se <b>suma al total</b> que paga el estudiante
    /// (en colones). Es ingreso de la plataforma, no del tutor: no entra en la
    /// liquidación ni en el cálculo del neto. Se cobra una sola vez por compra
    /// (un bloque de N horas la paga una vez) y queda congelada en la reserva.
    /// null o 0 = sin cargo (el checkout no muestra la fila).
    /// </summary>
    public int? PlatformFeeCrc { get; set; }

    /// <summary>
    /// Descripción corta del cargo que ve el estudiante en el desglose de precio
    /// (p. ej. «Comisión de servicio»). Obligatoria cuando 
    /// <see cref="PlatformFeeCrc"/> es mayor que 0.
    /// </summary>
    public string? PlatformFeeDescription { get; set; }

    /// <summary>Última actualización (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Admin que definió las reglas por última vez (auditoría informativa, sin FK).</summary>
    public Guid? UpdatedByUserId { get; set; }
}
