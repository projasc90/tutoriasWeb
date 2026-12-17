namespace AuraLearn.Application.Dto;

/// <summary>
/// DTO de tutor para el catálogo público (contrato con el frontend).
/// NextSlotAt: próximo slot disponible en UTC (null si no hay slots).
/// El frontend formatea a la zona CR usando Intl + America/Costa_Rica.
/// </summary>
public record TutorDto(
    Guid Id,
    string Name,
    string Credentials,
    string? Specialization,
    string Institution,
    decimal Rating,
    int Reviews,
    IReadOnlyList<string> Subjects,
    int PriceCrc,
    int PriceUsd,
    string Bio,
    bool Featured,
    DateTime? NextSlotAt,
    string? PhotoUrl = null)
{
    /// <summary>
    /// Zona horaria IANA del tutor (para etiquetar el motor de reserva). Null en
    /// documentos previos → el frontend cae a la zona de negocio.
    /// </summary>
    public string? TimeZoneId { get; init; }

    /// <summary>Título del bloque de metodología. Null = título por defecto de la UI.</summary>
    public string? ApproachTitle { get; init; }

    /// <summary>Pasos de metodología configurados por el tutor (0-3).</summary>
    public IReadOnlyList<TutorApproachItemDto>? ApproachItems { get; init; }

    /// <summary>El tutor ocultó el bloque de metodología en su perfil público.</summary>
    public bool ApproachHidden { get; init; }

    /// <summary>El tutor ocultó la sección de reseñas en su perfil público.</summary>
    public bool ReviewsHidden { get; init; }

    /// <summary>
    /// Todos los centros educativos del tutor. <c>Institution</c> (primer elemento)
    /// se mantiene por compatibilidad con clientes existentes.
    /// </summary>
    public IReadOnlyList<string> Institutions { get; init; } = [];
}

/// <summary>Resultado paginado genérico.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
