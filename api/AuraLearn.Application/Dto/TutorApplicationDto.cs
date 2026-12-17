using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Dto;

/// <summary>
/// Solicitud de postulación de un profesor (onboarding del tutor).
/// Espejo del formulario del wizard /postular del frontend.
/// </summary>
public record SubmitTutorApplicationRequest(
    string FullName,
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

    /// <summary>
    /// Teléfono de contacto y de cobro (SINPE Móvil). Obligatorio y de 8 dígitos;
    /// se normaliza descartando guiones, espacios y el prefijo +506.
    /// Va como propiedad para no romper las construcciones posicionales existentes.
    /// </summary>
    public string? Phone { get; init; }
}

/// <summary>Respuesta al enviar una postulación (202).</summary>
public record TutorApplicationResponse(Guid Id, string Status);

/// <summary>Estado de la postulación del usuario autenticado.</summary>
public record TutorApplicationStatusResponse(
    Guid Id,
    string Status,
    string? RejectionReason,
    DateTime SubmittedAt);

/// <summary>Postulación pendiente visible para el administrador (con sus documentos de verificación).</summary>
public record AdminTutorApplicationDto(
    Guid Id,
    Guid UserId,
    string Name,
    string Credentials,
    string? Specialization,
    string Institution,
    string Bio,
    IReadOnlyList<string> Subjects,
    int PriceCrc,
    int PriceUsd,
    string Status,
    DateTime SubmittedAt,
    IReadOnlyList<TutorDocumentItemDto> Documents)
{
    /// <summary>Teléfono de contacto/SINPE declarado en la postulación (8 dígitos).</summary>
    public string? Phone { get; init; }

    /// <summary>Todos los centros educativos declarados en la postulación.</summary>
    public IReadOnlyList<string> Institutions { get; init; } = [];
}

/// <summary>Decisión del administrador sobre una postulación.</summary>
public record VerifyTutorApplicationRequest(string Decision, string? Reason);

/// <summary>Códigos de error de la postulación.</summary>
public static class TutorApplicationErrors
{
    /// <summary>La aprobación exige los 3 tipos de documento de verificación cargados.</summary>
    public const string MissingDocuments = "MISSING_DOCUMENTS";
}

/// <summary>Resultado tipado de las operaciones de postulación (patrón AuthResult).</summary>
public record TutorApplicationResult<T>(
    T? Value,
    bool IsCreated = false,
    bool IsConflict = false,
    bool IsInvalid = false,
    bool IsUnauthorized = false,
    bool IsNotFound = false,
    bool IsFound = false,
    bool IsDecided = false,
    string? ErrorCode = null,
    string? ErrorDetail = null)
{
    public static TutorApplicationResult<T> Created(T value) => new(value, IsCreated: true);
    public static TutorApplicationResult<T> Conflict() => new(default, IsConflict: true);
    public static TutorApplicationResult<T> Conflict(string errorCode, string? detail = null) =>
        new(default, IsConflict: true, ErrorCode: errorCode, ErrorDetail: detail);
    public static TutorApplicationResult<T> Invalid() => new(default, IsInvalid: true);
    public static TutorApplicationResult<T> Unauthorized() => new(default, IsUnauthorized: true);
    public static TutorApplicationResult<T> NotFound() => new(default, IsNotFound: true);
    public static TutorApplicationResult<T> Found(T value) => new(value, IsFound: true);
    public static TutorApplicationResult<T> Decided(T value) => new(value, IsDecided: true);
}
