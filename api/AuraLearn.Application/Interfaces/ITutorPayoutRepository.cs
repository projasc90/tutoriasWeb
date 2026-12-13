using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Puerto de liquidaciones al tutor (implementado por Infrastructure).
/// El importe de cada sesión se lee del ledger (<c>wallet_entries</c>), nunca de
/// <c>Reservation.PriceCrc</c>: así un cambio posterior de tarifa o de comisión
/// no altera dinero ya devengado.
/// </summary>
public interface ITutorPayoutRepository
{
    /// <summary>
    /// Créditos <c>TutorPayout</c> todavía no incluidos en ningún giro, con su
    /// reserva y el tutor dueño. Ordenados por fecha de sesión ascendente para
    /// que la selección en el panel sea predecible.
    /// </summary>
    /// <param name="tutorId">Filtra por tutor; null = todos los tutores.</param>
    /// <param name="tutorUserId">
    /// Filtra por usuario dueño del monedero (portal del tutor, que solo conoce
    /// el <c>sub</c> del JWT); null = sin filtro.
    /// </param>
    Task<IReadOnlyList<PendingPayoutRow>> GetPendingAsync(
        Guid? tutorId, Guid? tutorUserId, CancellationToken ct);

    /// <summary>Historial de giros (más recientes primero), con su número de sesiones.</summary>
    Task<IReadOnlyList<TutorPayoutBatchSummary>> GetHistoryAsync(Guid? tutorId, CancellationToken ct);

    /// <summary>
    /// Historial de giros de un tutor por <b>usuario</b> dueño del monedero: lo usa
    /// el portal del tutor, que conoce el <c>sub</c> del JWT y no el TutorId.
    /// </summary>
    Task<IReadOnlyList<TutorPayoutBatchSummary>> GetHistoryForUserAsync(
        Guid tutorUserId, CancellationToken ct);

    /// <summary>Un giro con sus sesiones, para el detalle y la descarga del comprobante.</summary>
    Task<TutorPayoutBatchDetail?> GetBatchAsync(Guid batchId, CancellationToken ct);

    /// <summary>¿Ya existe un giro con ese número de confirmación? (idempotencia)</summary>
    Task<bool> ConfirmationExistsAsync(string confirmationNumber, CancellationToken ct);

    /// <summary>
    /// Registra el giro completo en una sola transacción: lote, sesiones incluidas,
    /// marcado de los créditos con el lote y el débito del monedero del tutor.
    /// Bloquea la fila del usuario tutor (<c>FOR UPDATE</c>) para que dos giros
    /// concurrentes no puedan gastar dos veces el mismo saldo.
    /// </summary>
    Task CreateBatchAsync(
        TutorPayoutBatch batch,
        IReadOnlyList<TutorPayoutItem> items,
        Guid tutorUserId,
        int totalCrc,
        CancellationToken ct);

    /// <summary>
    /// ¿Alguna de estas reservas ya pertenece a un giro? Devuelve las que sí,
    /// para responder 422 en lugar de chocar contra el índice único.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetAlreadySettledReservationIdsAsync(
        IReadOnlyList<Guid> reservationIds, CancellationToken ct);
}

/// <summary>Sesión completada con crédito pendiente de girar.</summary>
/// <param name="PayoutEntryId">Id del crédito <c>TutorPayout</c> en el ledger.</param>
/// <param name="AmountCrc">Neto acreditado a la sesión (ya con comisión aplicada).</param>
public record PendingPayoutRow(
    Guid ReservationId,
    Guid PayoutEntryId,
    Guid TutorId,
    Guid TutorUserId,
    string TutorName,
    Guid StudentId,
    string StudentName,
    DateTime StartAt,
    DateTime EndAt,
    int AmountCrc)
{
    /// <summary>Teléfono de contacto/SINPE del tutor (null si no lo registró).</summary>
    public string? TutorPhone { get; init; }
}

/// <summary>Fila del historial de giros.</summary>
public record TutorPayoutBatchSummary(
    Guid Id,
    Guid TutorId,
    string TutorName,
    int TotalCrc,
    string ConfirmationNumber,
    int SessionCount,
    bool HasComprobante,
    DateTime CreatedAt);

/// <summary>Giro con su detalle de sesiones.</summary>
public record TutorPayoutBatchDetail(
    TutorPayoutBatch Batch,
    string TutorName,
    IReadOnlyList<TutorPayoutItemDetail> Items);

/// <summary>Sesión incluida en un giro, con datos para el comprobante.</summary>
public record TutorPayoutItemDetail(
    Guid ReservationId,
    string StudentName,
    DateTime StartAt,
    int AmountCrc);
