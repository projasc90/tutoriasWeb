using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto de liquidaciones al tutor usando EF Core.
///
/// El importe siempre proviene del ledger (<c>wallet_entries</c> con
/// <c>Reason = TutorPayout</c>), no de <c>Reservation.PriceCrc</c>: el crédito ya
/// refleja la comisión vigente cuando se completó la sesión.
/// </summary>
public class TutorPayoutRepository(AuraLearnDbContext db) : ITutorPayoutRepository
{
    public async Task<IReadOnlyList<PendingPayoutRow>> GetPendingAsync(
        Guid? tutorId, Guid? tutorUserId, CancellationToken ct)
    {
        var query =
            from w in db.WalletEntries.AsNoTracking()
            join r in db.Reservations.AsNoTracking() on w.ReservationId equals (Guid?)r.Id
            join s in db.Slots.AsNoTracking() on r.SlotId equals s.Id
            join t in db.Tutors.AsNoTracking() on s.TutorId equals t.Id
            join student in db.Users.AsNoTracking() on r.StudentId equals student.Id
            where w.Reason == WalletEntryReason.TutorPayout
               && w.PayoutBatchId == null
               && w.AmountCrc > 0
               && r.Status == ReservationStatus.Completed
            select new { w, r, s, t, student };

        if (tutorId is not null)
            query = query.Where(x => x.t.Id == tutorId);

        if (tutorUserId is not null)
            query = query.Where(x => x.w.UserId == tutorUserId);

        return await query
            .OrderBy(x => x.s.StartAt)
            .Select(x => new PendingPayoutRow(
                x.r.Id,
                x.w.Id,
                x.t.Id,
                x.t.UserId ?? Guid.Empty,
                x.t.Name,
                x.student.Id,
                x.student.FullName,
                x.s.StartAt,
                x.s.EndAt,
                x.w.AmountCrc)
            {
                TutorPhone = x.t.Phone,
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TutorPayoutBatchSummary>> GetHistoryAsync(
        Guid? tutorId, CancellationToken ct)
    {
        var query =
            from b in db.TutorPayoutBatches.AsNoTracking()
            join t in db.Tutors.AsNoTracking() on b.TutorId equals t.Id
            select new { b, t };

        if (tutorId is not null)
            query = query.Where(x => x.t.Id == tutorId);

        return await query
            .OrderByDescending(x => x.b.CreatedAt)
            .Select(x => new TutorPayoutBatchSummary(
                x.b.Id,
                x.b.TutorId,
                x.t.Name,
                x.b.TotalCrc,
                x.b.ConfirmationNumber,
                db.TutorPayoutItems.Count(i => i.BatchId == x.b.Id),
                x.b.ComprobanteStoragePath != null,
                x.b.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TutorPayoutBatchSummary>> GetHistoryForUserAsync(
        Guid tutorUserId, CancellationToken ct) =>
        await (
            from b in db.TutorPayoutBatches.AsNoTracking()
            join t in db.Tutors.AsNoTracking() on b.TutorId equals t.Id
            where b.TutorUserId == tutorUserId
            orderby b.CreatedAt descending
            select new TutorPayoutBatchSummary(
                b.Id,
                b.TutorId,
                t.Name,
                b.TotalCrc,
                b.ConfirmationNumber,
                db.TutorPayoutItems.Count(i => i.BatchId == b.Id),
                b.ComprobanteStoragePath != null,
                b.CreatedAt))
            .ToListAsync(ct);

    public async Task<TutorPayoutBatchDetail?> GetBatchAsync(Guid batchId, CancellationToken ct)
    {
        var batch = await db.TutorPayoutBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == batchId, ct);
        if (batch is null) return null;

        var tutorName = await db.Tutors
            .AsNoTracking()
            .Where(t => t.Id == batch.TutorId)
            .Select(t => t.Name)
            .FirstOrDefaultAsync(ct) ?? "";

        var items = await (
                from i in db.TutorPayoutItems.AsNoTracking()
                join r in db.Reservations.AsNoTracking() on i.ReservationId equals r.Id
                join s in db.Slots.AsNoTracking() on r.SlotId equals s.Id
                join student in db.Users.AsNoTracking() on r.StudentId equals student.Id
                where i.BatchId == batchId
                orderby s.StartAt
                select new TutorPayoutItemDetail(
                    i.ReservationId, student.FullName, s.StartAt, i.AmountCrc))
            .ToListAsync(ct);

        return new TutorPayoutBatchDetail(batch, tutorName, items);
    }

    public async Task<bool> ConfirmationExistsAsync(string confirmationNumber, CancellationToken ct) =>
        await db.TutorPayoutBatches
            .AsNoTracking()
            .AnyAsync(b => b.ConfirmationNumber == confirmationNumber, ct);

    public async Task<IReadOnlyList<Guid>> GetAlreadySettledReservationIdsAsync(
        IReadOnlyList<Guid> reservationIds, CancellationToken ct) =>
        await db.TutorPayoutItems
            .AsNoTracking()
            .Where(i => reservationIds.Contains(i.ReservationId))
            .Select(i => i.ReservationId)
            .ToListAsync(ct);

    public async Task CreateBatchAsync(
        TutorPayoutBatch batch,
        IReadOnlyList<TutorPayoutItem> items,
        Guid tutorUserId,
        int totalCrc,
        CancellationToken ct)
    {
        await ReliableTransaction.RunOnceAsync(
            db,
            async strategyCt =>
            {
                // Serializa giros concurrentes del mismo tutor: el lock dura hasta el
                // commit, así el saldo leído después ya ve el giro anterior (ADR-006).
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT id FROM users WHERE id = {tutorUserId} FOR UPDATE", strategyCt);

                db.TutorPayoutBatches.Add(batch);
                db.TutorPayoutItems.AddRange(items);

                // Marca los créditos incluidos para que dejen de estar «pendientes».
                var reservationIds = items.Select(i => i.ReservationId).ToList();
                var credits = await db.WalletEntries
                    .Where(w => w.UserId == tutorUserId
                             && w.Reason == WalletEntryReason.TutorPayout
                             && w.PayoutBatchId == null
                             && w.ReservationId != null
                             && reservationIds.Contains(w.ReservationId.Value))
                    .ToListAsync(strategyCt);

                foreach (var credit in credits)
                    credit.PayoutBatchId = batch.Id;

                // Débito del monedero: lo devengado sale del saldo al girarlo.
                db.WalletEntries.Add(new WalletEntry
                {
                    Id = Guid.NewGuid(),
                    UserId = tutorUserId,
                    AmountCrc = -totalCrc,
                    Reason = WalletEntryReason.PayoutTransfer,
                    PayoutBatchId = batch.Id,
                    CreatedAt = DateTime.UtcNow,
                });

                await db.SaveChangesAsync(strategyCt);
                return true;
            },
            // Si el commit se cortó, el lote puede existir ya: no girar dos veces.
            verifySucceeded: async strategyCt => await db.TutorPayoutBatches
                .AsNoTracking()
                .AnyAsync(b => b.Id == batch.Id, strategyCt),
            ct);
    }
}
