namespace AuraLearn.Application.Dto;

/// <summary>
/// Reseña pública de un tutor. El autor se identifica con nombre abreviado
/// (nombre + inicial del apellido) para no exponer el nombre completo.
/// </summary>
public record ReviewDto(
    Guid Id,
    Guid TutorId,
    int Stars,
    string? Comment,
    string StudentDisplayName,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>Reseña desde la perspectiva de su autor (para el panel del estudiante).</summary>
public record MyReviewDto(
    Guid Id,
    Guid ReservationId,
    Guid TutorId,
    int Stars,
    string? Comment,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>Creación de reseña: 1 por reserva, dentro de la ventana de calificación.</summary>
public record CreateReviewRequest(Guid ReservationId, int Stars, string? Comment);

/// <summary>Edición de reseña: permitida solo durante las primeras 24 h.</summary>
public record UpdateReviewRequest(int Stars, string? Comment);

/// <summary>Códigos de error de negocio del dominio de reseñas (body <c>{ error }</c>).</summary>
public static class ReviewErrors
{
    public const string NotEligible = "REVIEW_NOT_ELIGIBLE";
    public const string AlreadyExists = "REVIEW_ALREADY_EXISTS";
    public const string EditWindowExpired = "REVIEW_EDIT_WINDOW_EXPIRED";
    public const string NotFound = "REVIEW_NOT_FOUND";
    public const string ValidationFailed = "VALIDATION_FAILED";
}

/// <summary>
/// Resultado tipado de las operaciones de reseña (patrón ReservationResult).
/// <see cref="ErrorMessage"/> transporta el código de negocio a devolver.
/// </summary>
public record ReviewResult<T>(
    T? Value,
    bool IsCreated = false,
    bool IsConflict = false,
    bool IsInvalid = false,
    bool IsNotFound = false,
    bool IsForbidden = false,
    string? ErrorMessage = null)
{
    public static ReviewResult<T> Created(T value) => new(value, IsCreated: true);
    public static ReviewResult<T> Found(T value) => new(value);
    public static ReviewResult<T> Conflict(string error) => new(default, IsConflict: true, ErrorMessage: error);
    public static ReviewResult<T> Invalid(string error) => new(default, IsInvalid: true, ErrorMessage: error);
    public static ReviewResult<T> NotFound() => new(default, IsNotFound: true, ErrorMessage: ReviewErrors.NotFound);
    public static ReviewResult<T> Forbidden() => new(default, IsForbidden: true);
}
