namespace AuraLearn.Application.Dto;

/// <summary>Institución de procedencia de un tutor (colegio o universidad).</summary>
public record InstitutionOptionDto(string Value, string Group);

/// <summary>
/// Catálogos de la plataforma servidos a todos los clientes (GET /api/catalogs).
/// Son listas de apoyo para filtros y formularios: no contienen PII ni datos de
/// usuario, por eso el endpoint es anónimo.
/// </summary>
public record CatalogsDto(
    IReadOnlyList<InstitutionOptionDto> Institutions,
    IReadOnlyList<string> InstitutionGroups,
    IReadOnlyList<string> Levels,
    IReadOnlyList<string> Availabilities,
    IReadOnlyList<string> RatingFilters,
    IReadOnlyList<string> TimeZones,
    IReadOnlyList<string> SuggestedSubjects,
    int PriceMinCrc,
    int PriceMaxCrc,
    int PriceStepCrc,
    int MaxBlockSessions,
    int CrcPerUsd,
    DateTime UpdatedAt);
