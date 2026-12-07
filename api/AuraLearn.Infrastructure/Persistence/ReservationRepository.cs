using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto IReservationRepository usando EF Core.
/// </summary>
public class ReservationRepository : IReservationRepository
{
    private readonly AuraLearnDbContext _db;

    public ReservationRepository(AuraLearnDbContext db) => _db = db;

    public async Task<Reservation?> GetActiveBySlotAsync(Guid slotId, CancellationToken ct)
    {
        // Solo estados que bloquean el slot (índice único parcial: status IN (1,2))
        return await _db.Reservations
            .Where(r => r.SlotId == slotId &&
                        (r.Status == Domain.Enums.ReservationStatus.PendingPayment ||
                         r.Status == Domain.Enums.ReservationStatus.Confirmed))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Reservation?> GetByIdempotencyKeyAsync(string key, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .FirstOrDefaultAsync(r => r.IdempotencyKey == key, ct);
    }

    public async Task<Reservation?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<Reservation?> GetByConfirmationNumberAsync(string number, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.ConfirmationNumber == number, ct);
    }

    public async Task<IReadOnlyList<Reservation>> GetByStudentAsync(
        Guid studentId, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .Include(r => r.Student)
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Reservation>> GetPendingComprobantesAsync(CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .Include(r => r.Student)
            .Where(r => r.Status == Domain.Enums.ReservationStatus.PendingPayment &&
                        r.ConfirmationNumber != null)
            .OrderBy(r => r.ComprobanteSubmittedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Reservation>> GetByTutorUserAsync(
        Guid tutorUserId, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .Include(r => r.Student)
            .Where(r => r.Slot.Tutor.UserId == tutorUserId)
            .OrderByDescending(r => r.Slot.StartAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task AddAsync(Reservation reservation, CancellationToken ct)
    {
        await _db.Reservations.AddAsync(reservation, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Reservation reservation, CancellationToken ct)
    {
        _db.Reservations.Update(reservation);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Transacción explícita: el cierre de la sesión y el asiento con el neto al
    /// tutor deben persistirse juntos o no persistirse (skill SINPE, idempotencia).
    /// El guard contra doble acreditación es el índice único parcial
    /// <c>ux_wallet_entries_tutor_payout_reservation</c>; aquí se consulta antes
    /// para devolver un resultado limpio en lugar de una excepción de BD.
    /// </summary>
    public Task CompleteWithPayoutAsync(
        Reservation reservation, WalletEntry payout, CancellationToken ct)
    {
        // verifySucceeded: si el commit se corta, un reintento no debe acreditar
        // dos veces al tutor. El índice único es el guardián; esto evita la excepción.
        return ReliableTransaction.RunOnceAsync(
            _db,
            async strategyCt =>
            {
                var alreadyPaid = await _db.WalletEntries
                    .AsNoTracking()
                    .AnyAsync(w => w.ReservationId == reservation.Id
                                && w.Reason == WalletEntryReason.TutorPayout, strategyCt);

                _db.Reservations.Update(reservation);

                if (!alreadyPaid)
                {
                    _db.WalletEntries.Add(payout);
                }

                await _db.SaveChangesAsync(strategyCt);
                return true;
            },
            verifySucceeded: async strategyCt => await _db.WalletEntries
                .AsNoTracking()
                .AnyAsync(w => w.ReservationId == reservation.Id
                            && w.Reason == WalletEntryReason.TutorPayout, strategyCt),
            ct);
    }

    public async Task<IReadOnlyList<Reservation>> GetByBookingGroupAsync(
        Guid bookingGroupId, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .Include(r => r.Student)
            .Where(r => r.BookingGroupId == bookingGroupId)
            .OrderBy(r => r.Slot.StartAt)
            .ToListAsync(ct);
    }

    public async Task<Reservation?> GetByBookingGroupKeyAsync(
        string idempotencyKey, CancellationToken ct)
    {
        // Una sola clave cubre todo el bloque: basta con encontrar una reserva y
        // devolver el grupo entero, para que un reintento no cree solo la primera.
        return await _db.Reservations
            .Include(r => r.Slot).ThenInclude(s => s.Tutor)
            .FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey
                                   && r.BookingGroupId != null, ct);
    }

    /// <summary>
    /// Inserta el bloque completo o nada. El índice único parcial
    /// <c>ux_reservations_active_slot</c> es el guardián real contra el doble
    /// booking; si alguien tomó una de las horas entre la validación y el guardado,
    /// el SaveChanges lanza y se revierte la transacción entera.
    ///
    /// <paramref name="afterInsert"/> corre con las filas ya escritas, dentro de la
    /// misma transacción: ahí se registra el débito del monedero, que necesita el
    /// <c>reservation_id</c> real porque la FK es Restrict. También puede ajustar las
    /// filas (confirmarlas).
    ///
    /// Devuelve <c>false</c> solo cuando la BD rechazó el insert (una hora ya está
    /// tomada). Si el saldo del monedero no alcanza, las reservas se persisten igual
    /// en <c>PendingPayment</c> y el bloque sigue por el flujo SINPE: el cobro lo
    /// decide el delegado, no el resultado de este método.
    /// </summary>
    public Task<bool> TryAddBlockAsync(
        IReadOnlyList<Reservation> reservations,
        CancellationToken ct,
        Func<CancellationToken, Task<bool>>? afterInsert = null)
    {
        if (reservations.Count == 0) return Task.FromResult(true);

        return ReliableTransaction.RunAllowingRejectionAsync(
            _db,
            async strategyCt =>
            {
                _db.Reservations.AddRange(reservations);
                await _db.SaveChangesAsync(strategyCt);

                // El cobro (si aplica) y la confirmación se escriben en el mismo
                // commit: el bloque nunca queda a medio pagar. El resultado del
                // delegado (pagado o no) no cambia la persistencia: sin saldo el
                // bloque sigue vivo por SINPE.
                if (afterInsert is not null)
                {
                    await afterInsert(strategyCt);
                    await _db.SaveChangesAsync(strategyCt);
                }

                return true;
            },
            rejected: false,
            ct);
    }

    public Task<IReadOnlyList<Reservation>> MutateGroupAsync(
        Guid bookingGroupId,
        Action<IReadOnlyList<Reservation>> mutate,
        CancellationToken ct)
    {
        return ReliableTransaction.RunAllowingRejectionAsync(
            _db,
            async strategyCt =>
            {
                var group = await _db.Reservations
                    .Include(r => r.Slot).ThenInclude(s => s.Tutor)
                    .Where(r => r.BookingGroupId == bookingGroupId)
                    .OrderBy(r => r.Slot.StartAt)
                    .ToListAsync(strategyCt);

                mutate(group);
                await _db.SaveChangesAsync(strategyCt);
                return (IReadOnlyList<Reservation>)group;
            },
            // Un fallo de constraint en el bloque NO debe llegar al usuario como un
            // 500 opaco: lista vacía → el llamador responde 409/422.
            rejected: (IReadOnlyList<Reservation>)[],
            ct,
            onRejected: ex => Console.Error.WriteLine(
                $"[auralearn] MutateGroupAsync rechazado por la BD: {ex.InnerException?.Message ?? ex.Message}"));
    }
}
