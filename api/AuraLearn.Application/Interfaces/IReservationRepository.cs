using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto de acceso a datos de reservas (implementado por Infrastructure).</summary>
public interface IReservationRepository
{
    /// <summary>
    /// Busca una reserva activa (PendingPayment/Confirmed) del slot.
    /// Usada para detectar el conflicto ANTES del insert (el guardián real es el índice único parcial).
    /// </summary>
    Task<Reservation?> GetActiveBySlotAsync(Guid slotId, CancellationToken ct);

    /// <summary>Reserva por clave de idempotencia (replay del cliente).</summary>
    Task<Reservation?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct);

    Task<Reservation?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Reservas del estudiante, más recientes primero.</summary>
    Task<IReadOnlyList<Reservation>> GetByStudentAsync(Guid studentId, CancellationToken ct);

    /// <summary>Reservas de las sesiones que imparte el usuario con rol Tutor.</summary>
    Task<IReadOnlyList<Reservation>> GetByTutorUserAsync(Guid tutorUserId, CancellationToken ct);

    /// <summary>Comprobantes pendientes de decisión del admin (cola de pagos).</summary>
    Task<IReadOnlyList<Reservation>> GetPendingComprobantesAsync(CancellationToken ct);

    /// <summary>Busca una reserva por número de confirmación (idempotencia del comprobante).</summary>
    Task<Reservation?> GetByConfirmationNumberAsync(string confirmationNumber, CancellationToken ct);

    Task AddAsync(Reservation reservation, CancellationToken ct);

    Task UpdateAsync(Reservation reservation, CancellationToken ct);

    /// <summary>
    /// Cierra la sesión y acredita el neto al tutor en <b>una sola transacción</b>
    /// (regla del skill SINPE: el cambio de estado y el asiento contable no se
    /// separan). Si el crédito <c>TutorPayout</c> de la reserva ya existe, solo
    /// persiste el estado: un reintento no duplica el pago.
    /// </summary>
    /// <param name="reservation">Reserva ya mutada a <c>Completed</c>.</param>
    /// <param name="payout">Crédito a insertar (neto de comisión).</param>
    Task CompleteWithPayoutAsync(
        Reservation reservation, WalletEntry payout, CancellationToken ct);

    /// <summary>
    /// Reservas de un bloque de sesiones continuas, ordenadas por hora de inicio.
    /// Las usa el checkout (resumen del grupo), el comprobante y la decisión del Admin.
    /// </summary>
    Task<IReadOnlyList<Reservation>> GetByBookingGroupAsync(Guid bookingGroupId, CancellationToken ct);

    /// <summary>
    /// Reserva por clave de idempotencia incluyendo su grupo: un reintento del
    /// cliente sobre un bloque debe devolver el bloque entero, no una sola sesión.
    /// </summary>
    Task<Reservation?> GetByBookingGroupKeyAsync(string idempotencyKey, CancellationToken ct);

    /// <summary>
    /// Persiste el bloque y ejecuta <paramref name="afterInsert"/> con las filas ya
    /// escritas, todo dentro de <b>una sola transacción</b>: si una hora ya fue
    /// tomada por otro estudiante (el índice único parcial lo detecta al guardar)
    /// no se persiste ninguna y devuelve false.
    ///
    /// El cobro con monedero también corre aquí: necesita el <c>reservation_id</c>
    /// real (la FK es Restrict) y sus cambios se persisten antes del commit. Si el
    /// delegado devuelve <c>false</c> (saldo insuficiente) se revierte todo.
    /// </summary>
    Task<bool> TryAddBlockAsync(
        IReadOnlyList<Reservation> reservations,
        CancellationToken ct,
        Func<CancellationToken, Task<bool>>? afterInsert = null);

    /// <summary>
    /// Aplica una mutación a todas las reservas del bloque en una sola transacción
    /// (subir comprobante, aprobar o rechazar): el bloque nunca queda a medio pagar.
    /// Devuelve la lista ya mutada, ordenada por hora.
    /// </summary>
    Task<IReadOnlyList<Reservation>> MutateGroupAsync(
        Guid bookingGroupId,
        Action<IReadOnlyList<Reservation>> mutate,
        CancellationToken ct);
}
