using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Puerto de la configuración SINPE de plataforma (fila única editable por el
/// Admin). Mismo patrón que <c>IBookingRulesRepository</c>.
/// </summary>
public interface ISinpeAccountRepository
{
    /// <summary>Configuración vigente (null si la fila no existe todavía).</summary>
    Task<SinpeAccount?> GetAsync(CancellationToken ct);

    /// <summary>Upsert de la fila única.</summary>
    Task UpsertAsync(SinpeAccount account, CancellationToken ct);
}
