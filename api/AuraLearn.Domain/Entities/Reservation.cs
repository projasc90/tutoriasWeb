using AuraLearn.Domain.Enums;

namespace AuraLearn.Domain.Entities;

/// <summary>
/// Reserva de un slot por un estudiante, con su ciclo de pago SINPE.
/// La exclusividad del slot la garantiza el índice único parcial de BD sobre
/// (slot_id) WHERE status IN (PendingPayment, Confirmed) — no la validación en servicio.
/// </summary>
public class Reservation
{
    public Guid Id { get; set; }

    public Guid SlotId { get; set; }

    /// <summary>Estudiante que reserva (rol Estudiante).</summary>
    public Guid StudentId { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.PendingPayment;

    /// <summary>Precio CRC congelado al momento de reservar (snapshot del tutor).</summary>
    public int PriceCrc { get; set; }

    /// <summary>
    /// Comisión fija de servicio de la plataforma (CRC) congelada al reservar, si el
    /// Admin la tenía definida. Se suma a <see cref="PriceCrc"/> para obtener el monto
    /// que cubre el comprobante; es ingreso de la plataforma y no afecta la
    /// liquidación del tutor. En un bloque de sesiones continuas el cargo va <b>una
    /// sola vez</b>, en la primera reserva del grupo (las demás quedan en 0).
    /// </summary>
    public int PlatformFeeCrc { get; set; }

    /// <summary>Clave de idempotencia del request de creación (reintentos del cliente).</summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>
    /// Bloque de sesiones continuas reservadas en una sola compra. Null en una
    /// reserva suelta. Las N reservas del bloque comparten comprobante SINPE, se
    /// confirman juntas y se rechazan juntas: no debe quedar un bloque a medio pagar.
    /// </summary>
    public Guid? BookingGroupId { get; set; }

    /// <summary>Materia elegida de las que imparte el tutor (obligatoria).</summary>
    public string? Subject { get; set; }

    /// <summary>
    /// Temas o ejercicios que el estudiante quiere resolver (opcional, ≤300).
    /// El estudiante lo escribe en el checkout y el tutor lo ve en su sesión.
    /// </summary>
    public string? Topics { get; set; }

    /// <summary>Límite para subir comprobante; al vencer, la reserva expira y el slot se libera.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Número de confirmación SINPE (clave única: idempotencia de acreditación).</summary>
    public string? ConfirmationNumber { get; set; }

    /// <summary>
    /// Ruta de storage del comprobante que subió el estudiante (imagen o PDF).
    /// Cuelga del id del estudiante: el servidor no acepta una ruta ajena.
    /// En un bloque, todas las reservas apuntan al mismo archivo.
    /// </summary>
    public string? ComprobanteStoragePath { get; set; }

    public string? ComprobanteFileName { get; set; }

    public string? ComprobanteContentType { get; set; }

    public long? ComprobanteSizeBytes { get; set; }

    /// <summary>Monto declarado en el comprobante (CRC); validado contra PriceCrc.</summary>
    public int? ComprobanteAmountCrc { get; set; }

    /// <summary>Teléfono emisor declarado en el comprobante (opcional, para auditoría).</summary>
    public string? ComprobantePhone { get; set; }

    public DateTime? ComprobanteSubmittedAt { get; set; }

    /// <summary>Motivo del rechazo del comprobante (decisión del Admin).</summary>
    public string? DecisionReason { get; set; }

    /// <summary>
    /// Justificación que escribe el tutor al cancelar la sesión. Es obligatoria en
    /// ese flujo y por eso su presencia identifica al autor: null significa que la
    /// cancelación la hizo el estudiante (que no necesita dar razones).
    /// </summary>
    public string? CancellationReason { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Enlace de la videollamada (Google Meet). Solo existe tras confirmar el pago:
    /// se crea al acreditar (monedero o aprobación del Admin) y se borra al cancelar.
    /// </summary>
    public string? MeetLink { get; set; }

    /// <summary>Id del evento en el calendario del organizador (necesario para borrarlo).</summary>
    public string? MeetEventId { get; set; }

    public DateTime? MeetCreatedAt { get; set; }

    /// <summary>Último error del proveedor de videollamada (diagnóstico del reintento).</summary>
    public string? MeetSyncError { get; set; }

    public Slot Slot { get; set; } = null!;
    public User Student { get; set; } = null!;
}
