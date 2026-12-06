using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto ICatalogsRepository usando EF Core. Upsert sobre
/// la fila única (id fijo <see cref="PlatformCatalog.SingletonId"/>).
/// </summary>
public class CatalogsRepository(AuraLearnDbContext db) : ICatalogsRepository
{
    public async Task<PlatformCatalog?> GetAsync(CancellationToken ct)
    {
        return await db.PlatformCatalogs
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpsertAsync(PlatformCatalog catalogs, CancellationToken ct)
    {
        catalogs.Id = PlatformCatalog.SingletonId;

        var existing = await db.PlatformCatalogs.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            db.PlatformCatalogs.Add(catalogs);
        }
        else
        {
            // Copia sobre la entidad tracked para evitar conflicto de tracking.
            existing.Content = catalogs.Content;
            existing.UpdatedAt = catalogs.UpdatedAt;
            existing.UpdatedByUserId = catalogs.UpdatedByUserId;
        }

        await db.SaveChangesAsync(ct);
    }
}
