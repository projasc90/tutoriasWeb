using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto IWalletRepository usando EF Core.
/// </summary>
public class WalletRepository(AuraLearnDbContext db) : IWalletRepository
{
    public async Task<int> GetBalanceAsync(Guid userId, CancellationToken ct)
    {
        var balance = await db.WalletEntries
            .Where(w => w.UserId == userId)
            .SumAsync(w => w.AmountCrc, ct);
        return balance;
    }

    public async Task AddAsync(WalletEntry entry, CancellationToken ct)
    {
        await db.WalletEntries.AddAsync(entry, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> HasTutorPayoutAsync(Guid reservationId, CancellationToken ct) =>
        await db.WalletEntries
            .AsNoTracking()
            .AnyAsync(w => w.ReservationId == reservationId
                        && w.Reason == WalletEntryReason.TutorPayout, ct);

    public Task<bool> TryDebitAsync(
        Guid userId, int amountCrc, Guid reservationId, CancellationToken ct)
        => ReliableTransaction.RunOnceAsync(
            db,
            async strategyCt => await DebitCoreAsync(userId, amountCrc, reservationId, strategyCt),
            // El débito deja un asiento con la reserva y el importe: si el commit
            // se cortó, este chequeo evita cobrar dos veces al reintentar.
            verifySucceeded: async strategyCt => await db.WalletEntries
                .AsNoTracking()
                .AnyAsync(w => w.UserId == userId
                            && w.ReservationId == reservationId
                            && w.Reason == WalletEntryReason.WalletPayment, strategyCt),
            ct);

    /// <summary>
    /// Débito sin abrir transacción: para el repositorio de reservas, que ya corre
    /// dentro de su propia transacción al persistir el bloque. El lock
    /// <c>FOR UPDATE</c> y el <c>SUM</c> quedan en la misma transacción del llamador.
    ///
    /// <paramref name="reservationId"/> es nullable a propósito: el asiento nace sin
    /// ancla cuando el bloque todavía no tiene filas (se rellenaría en un segundo
    /// paso), y la FK es Restrict.
    /// </summary>
    public Task<bool> TryDebitInCurrentTransactionAsync(
        Guid userId, int amountCrc, Guid? reservationId, CancellationToken ct)
        => DebitCoreAsync(userId, amountCrc, reservationId, ct);

    /// <summary>
    /// Serializa débitos concurrentes del mismo usuario con <c>FOR UPDATE</c>: el
    /// lock dura hasta el fin de la transacción, así el <c>SUM</c> leído a
    /// continuación ya ve el estado final. No abre transacción propia.
    /// </summary>
    private async Task<bool> DebitCoreAsync(
        Guid userId, int amountCrc, Guid? reservationId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM users WHERE id = {userId} FOR UPDATE", ct);

        var balance = await db.WalletEntries
            .Where(w => w.UserId == userId)
            .SumAsync(w => w.AmountCrc, ct);

        if (balance < amountCrc)
            return false;

        await db.WalletEntries.AddAsync(new WalletEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AmountCrc = -amountCrc,
            Reason = WalletEntryReason.WalletPayment,
            ReservationId = reservationId,
            CreatedAt = DateTime.UtcNow,
        }, ct);

        await db.SaveChangesAsync(ct);
        return true;
    }
}
