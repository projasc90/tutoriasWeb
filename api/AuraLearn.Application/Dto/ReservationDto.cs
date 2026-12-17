using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Dto;

/// <summary>Slot disponible de un tutor (contrato con el frontend).</summary>
public record SlotDto(Guid Id, Guid TutorId, DateTime StartAt, DateTime EndAt);

/// <summary>Información de pago SINPE para completar la reserva.</summary>
public record PaymentInfoDto(string ReceptorPhone, int AmountCrc, string Currency, DateTime ExpiresAt)
{
    /// <summary>Nombre del titular de la cuenta receptora (configurado por el Admin).</summary>
    public string? ReceptorName { get; init; }

    /// <summary>Motivo que el estudiante debe escribir en el pase SINPE.</summary>
    public string? PaymentReason { get; init; }
}

/// <summary>
/// Reserva desde la perspectiva del estudiante.
/// PaymentInfo solo está presente cuando se acaba de crear la reserva (respuesta 201 del POST).
/// </summary>
public record ReservationDto(
    Guid Id,
    Guid SlotId,
    Guid TutorId,
    string TutorName,
    string StudentName,
    DateTime StartAt,
    DateTime EndAt,
    ReservationStatus Status,
    int PriceCrc,
    DateTime ExpiresAt,
    string? ConfirmationNumber,
    string? DecisionReason,
    DateTime CreatedAt,
    string? MeetLink)
{
    /// <summary>Presente solo en la respuesta de creación de reserva (201).</summary>
    public PaymentInfoDto? PaymentInfo { get; init; }

    /// <summary>
    /// Comisión fija de servicio de la plataforma congelada al reservar (CRC). 0 = sin
    /// cargo: el checkout no muestra la fila y <see cref="TotalCrc"/> iguala
    /// <see cref="PriceCrc"/>.
    /// </summary>
    public int PlatformFeeCrc { get; init; }

    /// <summary>
    /// Monto total que debe cubrir el comprobante: precio del tutor + comisión fija.
    /// Derivado, no se guarda: nunca puede quedar inconsistente con sus sumandos.
    /// </summary>
    public int TotalCrc => PriceCrc + PlatformFeeCrc;

    /// <summary>
    /// Teléfono de contacto/SINPE del tutor. Solo se rellena cuando la sesión está
    /// <c>Confirmed</c> o <c>Completed</c>: es un dato personal y no debe viajar en
    /// una reserva que aún no se ha pagado (ni quedar en la caché del navegador de
    /// un estudiante que nunca completó el pago).
    /// </summary>
    public string? TutorPhone { get; init; }

    /// <summary>
    /// Último error del proveedor de videollamada (diagnóstico del reintento).
    /// Solo se rellena para Admin y tutor dueño; el estudiante no lo necesita.
    /// </summary>
    public string? MeetSyncError { get; init; }

    /// <summary>
    /// Bloque de sesiones continuas al que pertenece la reserva (null si es suelta).
    /// Todas las reservas de un bloque comparten comprobante y se confirman juntas.
    /// </summary>
    public Guid? BookingGroupId { get; init; }

    /// <summary>Materia elegida de las que imparte el tutor.</summary>
    public string? Subject { get; init; }

    /// <summary>
    /// Temas o ejercicios concretos que el estudiante escribió en el checkout.
    /// El tutor los ve junto a los datos del alumno en su panel de sesiones.
    /// </summary>
    public string? Topics { get; init; }

    /// <summary>Ruta de storage del comprobante adjunto (null si no se subió).</summary>
    public string? ComprobanteStoragePath { get; init; }

    /// <summary>
    /// Justificación que escribió el tutor al cancelar. Null cuando la reserva no
    /// está cancelada o cuando la canceló el estudiante: la presencia del texto es
    /// lo que permite al estudiante saber que fue el tutor y por qué.
    /// </summary>
    public string? CancellationReason { get; init; }

    /// <summary>
    /// Resumen del bloque para el checkout: todas sus reservas y el monto total a
    /// transferir. Solo se rellena cuando <see cref="BookingGroupId"/> no es null.
    /// </summary>
    public BookingGroupDto? Group { get; init; }
}

/// <summary>Bloque de sesiones continuas visto desde el checkout.</summary>
/// <param name="ReservationIds">Todas las reservas del bloque, en orden de hora.</param>
/// <param name="TotalCrc">Monto que debe cubrir el único comprobante SINPE.</param>
/// <param name="SessionCount">Número de sesiones del bloque.</param>
public record BookingGroupDto(
    Guid GroupId,
    IReadOnlyList<Guid> ReservationIds,
    DateTime StartAt,
    DateTime EndAt,
    int SessionCount,
    int TotalCrc)
{
    /// <summary>
    /// Comisión fija de servicio incluida en <see cref="TotalCrc"/>. Se cobra una sola
    /// vez por compra, aunque el bloque tenga varias sesiones.
    /// </summary>
    public int PlatformFeeCrc { get; init; }

    /// <summary>Precio de las sesiones sin el cargo de servicio (<see cref="TotalCrc"/> menos la comisión).</summary>
    public int SubtotalCrc => TotalCrc - PlatformFeeCrc;
}

/// <summary>
/// Solicitud de creación de reserva (idempotente por clave).
/// UseWalletBalance: pagar directo con el saldo del monedero si alcanza (ADR-006);
/// si no alcanza, cae automáticamente al flujo SINPE normal.
/// </summary>
public record CreateReservationRequest(
    Guid SlotId,
    string IdempotencyKey,
    bool UseWalletBalance = false,
    string? Subject = null);

/// <summary>
/// Solicitud de un bloque de sesiones <b>continuas</b> del mismo tutor, pagadas
/// con un solo comprobante SINPE (ADR-021).
/// </summary>
/// <param name="SlotIds">Horas consecutivas, en cualquier orden; el servidor las ordena.</param>
/// <param name="IdempotencyKey">Reintentos del cliente con la misma clave devuelven el bloque.</param>
/// <param name="Subject">Materia elegida de las que imparte el tutor (obligatoria).</param>
/// <param name="UseWalletBalance">
/// Si el saldo cubre el <b>total</b> del bloque se paga entero del monedero; si no,
/// cae a SINPE del total (nunca a un pago parcial).
/// </param>
public record CreateBookingBlockRequest(
    IReadOnlyList<Guid> SlotIds,
    string IdempotencyKey,
    bool UseWalletBalance = false,
    string? Subject = null);

/// <summary>Códigos de error de los bloques de sesiones continuas.</summary>
public static class BookingBlockErrors
{
    /// <summary>Sin slots o más de los permitidos.</summary>
    public const string InvalidCount = "BLOCK_INVALID_COUNT";

    /// <summary>Las horas no son consecutivas (hay un hueco entre dos sesiones).</summary>
    public const string NotContiguous = "BLOCK_NOT_CONTIGUOUS";

    /// <summary>Los slots pertenecen a tutores distintos.</summary>
    public const string MixedTutors = "BLOCK_MIXED_TUTORS";

    /// <summary>Alguna de las horas ya tiene una reserva activa.</summary>
    public const string SlotAlreadyReserved = "BLOCK_SLOT_ALREADY_RESERVED";

    /// <summary>Alguna de las horas ya pasó.</summary>
    public const string SlotInPast = "BLOCK_SLOT_IN_PAST";

    /// <summary>La clave de idempotencia no cabe en la columna (varchar(100)).</summary>
    public const string InvalidIdempotencyKey = "BLOCK_INVALID_IDEMPOTENCY_KEY";

    /// <summary>La materia no está entre las que imparte el tutor.</summary>
    public const string InvalidSubject = "BLOCK_INVALID_SUBJECT";
}

/// <summary>Máximo de sesiones continuas por bloque (fijado en código).</summary>
public static class BookingBlockLimits
{
    public const int MaxSessions = 4;

    /// <summary>
    /// Longitud máxima de la clave de idempotencia: el límite real es la columna
    /// `reservations.idempotency_key` (varchar(100)). Se valida en el servicio para
    /// no dejar que Postgres rechace el INSERT con un 500.
    /// </summary>
    public const int MaxIdempotencyKeyLength = 100;
}

/// <summary>
/// Solicitud de comprobante SINPE del estudiante.
/// </summary>
/// <param name="ConfirmationNumber">
/// Número de referencia del comprobante. <b>Opcional</b>: null, vacío o solo
/// espacios equivale a «sin número» (no se usa para idempotencia).
/// </param>
/// <param name="AmountCrc">Monto declarado (se valida contra el total de la reserva o del bloque).</param>
/// <param name="Phone">Teléfono emisor.</param>
/// <param name="Comprobante">
/// Archivo del comprobante (PDF/JPG/PNG). <b>Obligatorio</b>: el servidor valida
/// que exista en el storage, su tipo y tamaño reales, y que la ruta cuelgue del
/// id del estudiante (nadie puede adoptar el archivo de otro).
/// </param>
public record SubmitComprobanteRequest(
    string? ConfirmationNumber,
    int AmountCrc,
    string? Phone,
    ComprobanteAttachmentRequest? Comprobante = null);

/// <summary>Decisión del admin sobre un comprobante.</summary>
public record DecidePaymentRequest(string Decision, string? Reason);

/// <summary>
/// Cancelación de una sesión por parte del tutor. La justificación es obligatoria:
/// el estudiante tiene derecho a saber por qué le cancelaron.
///
/// Es <c>sealed class</c> con <c>{ get; init; }</c> y no un record posicional: el
/// binder de minimal APIs/controllers no enlaza por nombre un record posicional
/// (GOTCHA-078) y el motivo llegaría siempre null.
/// </summary>
public sealed class CancelReservationByTutorRequest
{
    /// <summary>Justificación escrita por el tutor.</summary>
    public string? Reason { get; init; }

    /// <summary>Longitud mínima del motivo (mismo umbral que el rechazo del Admin).</summary>
    public const int MinReasonLength = 10;

    /// <summary>Longitud máxima del motivo (espejo de <c>reservations.cancellation_reason</c>).</summary>
    public const int MaxReasonLength = 300;
}

/// <summary>
/// Temas de la sesión que el estudiante escribe en el checkout (opcional).
/// Se puede enviar antes o después del comprobante: no bloquea el pago.
/// </summary>
/// <param name="Topics">Texto libre ≤300 caracteres; vacío o null lo borra.</param>
public record UpdateReservationTopicsRequest(string? Topics)
{
    /// <summary>Longitud máxima permitida (espejo de la columna <c>reservations.topics</c>).</summary>
    public const int MaxTopicsLength = 300;
}

/// <summary>Comprobante pendiente de revisión (cola del admin).</summary>
public record AdminPaymentDto(
    Guid ReservationId,
    Guid StudentId,
    string StudentName,
    Guid TutorId,
    string TutorName,
    DateTime StartAt,
    int PriceCrc,
    string? ConfirmationNumber,
    int? ComprobanteAmountCrc,
    string? ComprobantePhone,
    DateTime SubmittedAt)
{
    /// <summary>
    /// Comisión fija de servicio incluida en el comprobante (CRC). 0 = sin cargo.
    /// Si está pendiente de aprobación, este monto ya es ingreso de la plataforma.
    /// </summary>
    public int PlatformFeeCrc { get; init; }
}

/// <summary>Saldo del monedero del estudiante.</summary>
public record WalletBalanceDto(int BalanceCrc);

/// <summary>
/// Configuración de SINPE (inyectada desde appsettings).
/// </summary>
public sealed record SinpeConfig(string ReceptorPhone);

/// <summary>
/// DTO interno del validador de comprobante SINPE (construido por ReservationService
/// antes de llamar al validador).
/// </summary>
public record SinpeComprobanteDto(
    string? ConfirmationNumber,
    int AmountCrc,
    string ReceptorPhone,
    string ReservationPhone,
    DateTime WindowStart,
    DateTime WindowEnd,
    int PriceCrc,
    DateTime? ComprobanteSubmittedAt = null,
    string? Phone = null);

/// <summary>
/// Resultado tipado de las operaciones de reserva (patrón TutorApplicationResult).
/// Flags adicionales: IsGone (slot ya no existe), IsForbidden (no es dueño).
/// </summary>
public record ReservationResult<T>(
    T? Value,
    bool IsCreated = false,
    bool IsConflict = false,
    bool IsInvalid = false,
    bool IsUnauthorized = false,
    bool IsNotFound = false,
    bool IsFound = false,
    bool IsDecided = false,
    bool IsGone = false,
    bool IsForbidden = false,
    bool IsUnavailable = false)
{
    public static ReservationResult<T> Created(T value) => new(value, IsCreated: true);
    public static ReservationResult<T> Conflict() => new(default, IsConflict: true);
    public static ReservationResult<T> Invalid() => new(default, IsInvalid: true);
    public static ReservationResult<T> Unauthorized() => new(default, IsUnauthorized: true);
    public static ReservationResult<T> NotFound() => new(default, IsNotFound: true);
    public static ReservationResult<T> Found(T value) => new(value, IsFound: true);
    public static ReservationResult<T> Decided(T value) => new(value, IsDecided: true);
    public static ReservationResult<T> Gone() => new(default, IsGone: true);
    public static ReservationResult<T> Forbidden() => new(default, IsForbidden: true);
    public static ReservationResult<T> Unavailable() => new(default, IsUnavailable: true);
}
