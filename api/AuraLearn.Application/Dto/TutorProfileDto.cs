namespace AuraLearn.Application.Dto;

/// <summary>
/// Perfil del tutor autenticado (GET /api/tutors/me/profile).
/// Excluye campos no editables por el tutor: Rating, Reviews, Featured y Name
/// (el nombre viene de la cuenta de usuario).
/// </summary>
public record TutorProfileResponse(
    Guid Id,
    string Name,
    string Credentials,
    string? Specialization,
    string Institution,
    string Bio,
    IReadOnlyList<string> Subjects,
    int PriceCrc,
    int PriceUsd,
    string VerificationStatus,
    string? RejectionReason,
    string? PhotoUrl = null)
{
    /// <summary>Título del bloque de metodología (null = título por defecto de la UI).</summary>
    public string? ApproachTitle { get; init; }

    /// <summary>Pasos de metodología (0-3) en el contrato tipado.</summary>
    public IReadOnlyList<TutorApproachItemDto> ApproachItems { get; init; } = [];

    /// <summary>Oculta el bloque de metodología en el perfil público.</summary>
    public bool ApproachHidden { get; init; }

    /// <summary>Oculta la sección de reseñas en el perfil público.</summary>
    public bool ReviewsHidden { get; init; }

    /// <summary>
    /// Teléfono de contacto/SINPE del tutor (8 dígitos). El Admin lo usa para el giro
    /// de liquidaciones y el estudiante lo ve en sus sesiones pagadas. null en los
    /// perfiles creados antes de existir el campo.
    /// </summary>
    public string? Phone { get; init; }

    /// <summary>
    /// Todos los centros educativos del tutor. <c>Institution</c> (primer elemento)
    /// se mantiene por compatibilidad con clientes existentes.
    /// </summary>
    public IReadOnlyList<string> Institutions { get; init; } = [];
}

/// <summary>
/// Actualización del perfil por parte del tutor autenticado (PUT /api/tutors/me/profile).
/// Mismas reglas de negocio que la postulación (SubmitTutorApplicationValidator).
/// </summary>
public record UpdateTutorProfileRequest(
    string Credentials,
    string? Specialization,
    string? Institution,
    string Bio,
    IReadOnlyList<string> Subjects,
    int PriceCrc,
    int PriceUsd)
{
    /// <summary>
    /// Centros educativos (1-5). Si llega, tiene prioridad sobre <c>Institution</c>
    /// (campo heredado de un solo valor).
    /// </summary>
    public IReadOnlyList<string>? Institutions { get; init; }
    /// <summary>Título del bloque de metodología (≤120). Null = título por defecto.</summary>
    public string? ApproachTitle { get; init; }

    /// <summary>Pasos de metodología (máximo 3, cada título ≤60 y descripción ≤240).</summary>
    public IReadOnlyList<TutorApproachItemDto>? ApproachItems { get; init; }

    /// <summary>Oculta el bloque de metodología en el perfil público.</summary>
    public bool ApproachHidden { get; init; }

    /// <summary>Oculta la sección de reseñas en el perfil público.</summary>
    public bool ReviewsHidden { get; init; }

    /// <summary>
    /// Teléfono de contacto/SINPE. Obligatorio (8 dígitos); se normaliza en el
    /// servicio antes de persistirlo.
    /// </summary>
    public string? Phone { get; init; }
}

/// <summary>Códigos de error del perfil del tutor.</summary>
public static class TutorProfileErrors
{
    /// <summary>Un tutor rechazado no edita el perfil: la re-postulación actualiza todos los campos.</summary>
    public const string ProfileRejected = "PROFILE_REJECTED_USE_REAPPLY";
}

/// <summary>Resultado tipado de las operaciones de perfil (patrón TutorApplicationResult).</summary>
public record TutorProfileResult<T>(
    T? Value,
    bool IsFound = false,
    bool IsUpdated = false,
    bool IsInvalid = false,
    bool IsNotFound = false,
    bool IsConflict = false,
    string? ErrorCode = null)
{
    public static TutorProfileResult<T> Found(T value) => new(value, IsFound: true);
    public static TutorProfileResult<T> Updated(T value) => new(value, IsUpdated: true);
    public static TutorProfileResult<T> Invalid() => new(default, IsInvalid: true);
    public static TutorProfileResult<T> NotFound() => new(default, IsNotFound: true);
    public static TutorProfileResult<T> Conflict(string errorCode) =>
        new(default, IsConflict: true, ErrorCode: errorCode);
}
