using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto <see cref="ISinpeAccountRepository"/> con EF Core.
/// Upsert sobre la fila única (id fijo <see cref="SinpeAccount.SingletonId"/>).
/// </summary>
public class SinpeAccountRepository(AuraLearnDbContext db) : ISinpeAccountRepository
{
    public async Task<SinpeAccount?> GetAsync(CancellationToken ct)
    {
        return await db.SinpeAccount
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpsertAsync(SinpeAccount account, CancellationToken ct)
    {
        account.Id = SinpeAccount.SingletonId;

        var existing = await db.SinpeAccount.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            db.SinpeAccount.Add(account);
        }
        else
        {
            // Copia sobre la entidad tracked para evitar conflicto de tracking.
            // `SetValues` copia todas las escalares por nombre: enumerar campos a
            // mano hizo que un campo nuevo (platform_fee_crc) se guardara en memoria
            // pero nunca en BD (ERR-BE-017).
            db.Entry(existing).CurrentValues.SetValues(account);
        }

        await db.SaveChangesAsync(ct);
    }
}
