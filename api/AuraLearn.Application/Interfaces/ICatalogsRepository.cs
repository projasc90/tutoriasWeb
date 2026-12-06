using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto de los catálogos de plataforma (fila única).</summary>
public interface ICatalogsRepository
{
    /// <summary>Fila única de catálogos (null si aún no existe en BD).</summary>
    Task<PlatformCatalog?> GetAsync(CancellationToken ct);

    /// <summary>Inserta o actualiza la fila única (upsert idempotente).</summary>
    Task UpsertAsync(PlatformCatalog catalogs, CancellationToken ct);
}
