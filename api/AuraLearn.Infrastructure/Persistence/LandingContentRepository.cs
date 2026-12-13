using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto ILandingContentRepository usando EF Core.
/// Upsert sobre la fila única (id fijo <see cref="LandingSettings.SingletonId"/>).
/// </summary>
public class LandingContentRepository(AuraLearnDbContext db) : ILandingContentRepository
{
    public async Task<LandingSettings?> GetAsync(CancellationToken ct)
    {
        return await db.LandingSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpsertAsync(LandingSettings settings, CancellationToken ct)
    {
        settings.Id = LandingSettings.SingletonId;

        var existing = await db.LandingSettings.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            db.LandingSettings.Add(settings);
        }
        else
        {
            // Copia sobre la entidad tracked para evitar conflicto de tracking.
            // `SetValues` copia todas las escalares por nombre (ERR-BE-017: enumerar
            // campos a mano descarta en silencio los que se añadan después).
            db.Entry(existing).CurrentValues.SetValues(settings);
        }

        await db.SaveChangesAsync(ct);
    }
}
