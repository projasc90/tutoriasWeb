using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Dto;

/// <summary>
/// Tutor visto desde el panel de administración: incluye datos editables y de
/// estado que el catálogo público no expone (cuenta activa, estado de
/// verificación, número de sesiones y monto pendiente de girar).
/// </summary>
/// <param name="UserId">Usuario dueño del perfil (null en los tutores del seed demo).</param>
/// <param name="IsActive">Cuenta del usuario dueño (true si no tiene usuario vinculado).</param>
/// <param name="PendingPayoutCrc">Suma de liquidaciones acreditadas aún no giradas al tutor.</param>
public record AdminTutorDto(
    Guid Id,
    Guid? UserId,
    string Name,
    string Email,
    string Credentials,
    string? Specialization,
    string Institution,
    IReadOnlyList<string> Subjects,
    int PriceCrc,
    int PriceUsd,
    string Bio,
    bool Featured,
    VerificationStatus VerificationStatus,
    decimal Rating,
    int Reviews,
    bool IsActive,
    int CompletedSessions,
    int PendingPayoutCrc,
    DateTime CreatedAt)
{
    /// <summary>Todos los centros educativos del tutor (1-5).</summary>
    public IReadOnlyList<string> Institutions { get; init; } = [];
}

/// <summary>
/// Edición de los datos de perfil de un tutor desde el panel Admin.
/// El estado de la cuenta (<c>IsActive</c>) se gestiona aparte, con
/// <c>PATCH /api/admin/users/{id}</c>: es un atributo del usuario, no del perfil.
/// </summary>
public record AdminUpdateTutorRequest(
    string? Name,
    string? Credentials,
    string? Specialization,
    string? Institution,
    int? PriceCrc,
    string? Bio,
    IReadOnlyList<string>? Subjects,
    bool? Featured)
{
    /// <summary>Centros educativos (1-5). Si llega, tiene prioridad sobre <c>Institution</c>.</summary>
    public IReadOnlyList<string>? Institutions { get; init; }
}

/// <summary>Criterios de búsqueda de tutores del panel Admin.</summary>
public record AdminTutorSearchCriteria(
    string? Query,
    VerificationStatus? VerificationStatus,
    bool? IsActive,
    int Page,
    int PageSize);

/// <summary>Códigos de error de la edición de tutores (body <c>{ error }</c> con 422).</summary>
public static class AdminTutorErrors
{
    public const string InvalidName = "ADMIN_TUTOR_NAME_INVALID";
    public const string InvalidCredentials = "ADMIN_TUTOR_CREDENTIALS_INVALID";
    public const string InvalidInstitution = "ADMIN_TUTOR_INSTITUTION_INVALID";
    public const string InvalidPrice = "ADMIN_TUTOR_PRICE_INVALID";
    public const string InvalidBio = "ADMIN_TUTOR_BIO_INVALID";
    public const string InvalidSpecialization = "ADMIN_TUTOR_SPECIALIZATION_INVALID";
    public const string InvalidSubjects = "ADMIN_TUTOR_SUBJECTS_INVALID";
    public const string NothingToUpdate = "ADMIN_TUTOR_UPDATE_EMPTY";
}
