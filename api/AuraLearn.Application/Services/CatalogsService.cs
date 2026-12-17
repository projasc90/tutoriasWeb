using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;

namespace AuraLearn.Application.Services;

/// <summary>
/// Caso de uso: lectura de los catálogos de plataforma. Si la fila no existe o
/// el JSON guardado es inválido, devuelve los defaults del código para que
/// ningún cliente se quede sin listas (mismo criterio que
/// <c>LandingContentService.WithBlanks</c>).
/// </summary>
public class CatalogsService(ICatalogsRepository repository)
{
    private static readonly DateTime DefaultUpdatedAt =
        new(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Catálogos vigentes (nunca null).</summary>
    public async Task<CatalogsDto> GetAsync(CancellationToken ct)
    {
        var row = await repository.GetAsync(ct);
        if (row is null)
            return CatalogsJson.Defaults(DefaultUpdatedAt);

        var stored = CatalogsJson.TryDeserialize(row.Content)
                     ?? CatalogsJson.Defaults(DefaultUpdatedAt);

        // El piso de precio subió a ₡7.000 (2026-12-16). Una fila guardada antes
        // puede traer el viejo 0: se eleva al piso para no seguir filtrando desde 0.
        return stored.PriceMinCrc >= CatalogsJson.PriceMinFloorCrc
            ? stored
            : stored with { PriceMinCrc = CatalogsJson.PriceMinFloorCrc };
    }
}
