using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto del contenido de la landing (fila única).</summary>
public interface ILandingContentRepository
{
    /// <summary>Fila única de contenido (null si aún no existe en BD).</summary>
    Task<LandingSettings?> GetAsync(CancellationToken ct);

    /// <summary>Inserta o actualiza la fila única (upsert idempotente).</summary>
    Task UpsertAsync(LandingSettings settings, CancellationToken ct);
}
