namespace AuraLearn.Application.Dto;

/// <summary>
/// Giro al tutor por SINPE: registra la salida de dinero de una o varias sesiones
/// completadas y descuenta el total del monedero del tutor.
///
/// El monto se calcula en el servidor sumando los créditos pendientes del ledger;
/// <see cref="AmountCrc"/> es solo el valor declarado en el comprobante y debe
/// coincidir con el total calculado (si no, 422 <c>PAYOUT_AMOUNT_MISMATCH</c>).
/// </summary>
/// <param name="ReservationIds">Sesiones completadas a incluir en el giro.</param>
/// <param name="ConfirmationNumber">Número de confirmación del SINPE (idempotencia).</param>
/// <param name="AmountCrc">Monto transferido según el comprobante.</param>
/// <param name="Phone">Teléfono del comprobante.</param>
/// <param name="Comprobante">Archivo del comprobante (imagen o PDF), ya subido al storage.</param>
/// <param name="Notes">Nota libre del Admin (auditoría del giro).</param>
public record CreateTutorPayoutRequest(
    IReadOnlyList<Guid> ReservationIds,
    string ConfirmationNumber,
    int AmountCrc,
    string? Phone,
    ComprobanteAttachmentRequest? Comprobante,
    string? Notes);

/// <summary>
/// Referencia al archivo del comprobante ya subido al storage. El API valida
/// tamaño y tipo reales contra el storage, igual que los documentos de
/// verificación (ADR-009). Lo usan tanto el giro al tutor como el pago del
/// estudiante: un único contrato para las dos evidencias.
/// </summary>
public record ComprobanteAttachmentRequest(
    string StoragePath,
    string FileName,
    string ContentType,
    long SizeBytes);

/// <summary>Sesión completada pendiente de girar (fila del panel de liquidaciones).</summary>
public record PendingTutorPayoutDto(
    Guid ReservationId,
    Guid TutorId,
    Guid TutorUserId,
    string TutorName,
    Guid StudentId,
    string StudentName,
    DateTime StartAt,
    DateTime EndAt,
    int AmountCrc)
{
    /// <summary>
    /// Teléfono de contacto/SINPE del tutor, para que el Admin lo tenga a mano al
    /// registrar el giro. null en perfiles anteriores al campo.
    /// </summary>
    public string? TutorPhone { get; init; }
}

/// <summary>Giro registrado (historial del panel y del portal del tutor).</summary>
public record TutorPayoutBatchDto(
    Guid Id,
    Guid TutorId,
    string TutorName,
    int TotalCrc,
    string ConfirmationNumber,
    int AmountCrc,
    string? Phone,
    int SessionCount,
    bool HasComprobante,
    string? Notes,
    DateTime CreatedAt);

/// <summary>Sesión incluida en un giro.</summary>
public record TutorPayoutItemDto(
    Guid ReservationId,
    string StudentName,
    DateTime StartAt,
    int AmountCrc);

/// <summary>Detalle de un giro (para reimprimir el comprobante del lote).</summary>
public record TutorPayoutBatchDetailDto(
    TutorPayoutBatchDto Batch,
    IReadOnlyList<TutorPayoutItemDto> Items);

/// <summary>Resumen de ganancias del tutor (portal /tutor/sesiones).</summary>
/// <param name="PendingCrc">Ya devengado y aún sin girar.</param>
/// <param name="SettledCrc">Total ya girado al tutor por SINPE.</param>
/// <param name="BalanceCrc">Saldo actual del monedero (créditos − giros).</param>
public record TutorEarningsDto(
    int PendingCrc,
    int SettledCrc,
    int BalanceCrc,
    IReadOnlyList<TutorPayoutBatchDto> Payouts);

/// <summary>
/// Límites del archivo de comprobante, compartidos por los dos flujos que lo usan
/// (el giro al tutor y el pago del estudiante). Espejo de la whitelist del blob
/// en el frontend y del validador del backend.
/// </summary>
public static class ComprobanteLimits
{
    /// <summary>Tipos MIME admitidos: imagen o PDF.</summary>
    public static readonly string[] AllowedContentTypes =
        ["application/pdf", "image/jpeg", "image/png"];

    /// <summary>Tope por archivo (5 MB).</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>Carpeta dentro del storage donde cuelgan los comprobantes.</summary>
    public const string Folder = "comprobante";
}

/// <summary>Códigos de error de las liquidaciones (body <c>{ error }</c> con 422).</summary>
public static class TutorPayoutErrors
{
    /// <summary>No se seleccionó ninguna sesión.</summary>
    public const string EmptySelection = "PAYOUT_EMPTY_SELECTION";

    /// <summary>Alguna sesión ya pertenece a un giro anterior.</summary>
    public const string AlreadySettled = "PAYOUT_ALREADY_SETTLED";

    /// <summary>Las sesiones seleccionadas no son del mismo tutor.</summary>
    public const string MixedTutors = "PAYOUT_MIXED_TUTORS";

    /// <summary>El número de confirmación ya se usó en otro giro.</summary>
    public const string ConfirmationReused = "PAYOUT_CONFIRMATION_REUSED";

    /// <summary>El monto declarado no coincide con el total calculado.</summary>
    public const string AmountMismatch = "PAYOUT_AMOUNT_MISMATCH";

    /// <summary>Comprobante ausente, con tipo no permitido o fuera de tamaño.</summary>
    public const string ProofInvalid = "PAYOUT_PROOF_INVALID";

    /// <summary>El saldo del tutor no cubre el total (no debería ocurrir con datos sanos).</summary>
    public const string InsufficientBalance = "PAYOUT_INSUFFICIENT_BALANCE";

    /// <summary>Alguna reserva no existe o no está completada.</summary>
    public const string ReservationNotPayoutable = "PAYOUT_RESERVATION_NOT_PAYOUTABLE";

    /// <summary>El tutor del giro no tiene usuario vinculado (no hay monedero que debitar).</summary>
    public const string TutorWithoutUser = "PAYOUT_TUTOR_WITHOUT_USER";
}
