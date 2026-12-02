using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;

namespace AuraLearn.Application.Services;

/// <summary>
/// Caso de uso de reseñas: calificar una sesión finalizada (1-5 estrellas +
/// comentario opcional) y mantener el rating denormalizado del tutor al día.
///
/// Reglas de negocio:
/// - Ventana de calificación: la reserva está <c>Completed</c> O ya pasó
///   <c>Slot.EndAt + 1 h</c> (lo que ocurra primero). No caduca después.
/// - Una sola reseña por reserva (garantizada también por índice único).
/// - Solo el estudiante dueño de la reserva puede reseñar/editar.
/// - Editable durante 24 h desde la creación; luego es inmutable.
/// - El rating del tutor se recalcula SIEMPRE desde reseñas reales.
/// </summary>
public class ReviewService(
    IReviewRepository reviews,
    IReservationRepository reservations,
    ITutorRepository tutors)
{
    /// <summary>Horas de gracia tras el fin de la sesión para poder calificar.</summary>
    public const int ReviewWindowHours = 1;

    /// <summary>Horas durante las que el autor puede editar su reseña.</summary>
    public const int EditWindowHours = 24;

    public const int MinStars = 1;
    public const int MaxStars = 5;
    public const int MaxCommentLength = 1000;
    public const int MinCommentLength = 10;

    /// <summary>
    /// Elegibilidad temporal de una sesión para ser calificada.
    /// Pura y estática: misma regla replicada en el frontend (solo UX).
    /// </summary>
    public static bool CanReview(ReservationStatus status, DateTime slotEndAt, DateTime now) =>
        status == ReservationStatus.Completed
        || (status == ReservationStatus.Confirmed
            && slotEndAt.AddHours(ReviewWindowHours) <= now);

    /// <summary>Crea la reseña de una reserva finalizada y recalcula el rating del tutor.</summary>
    public async Task<ReviewResult<MyReviewDto>> CreateAsync(
        Guid studentId, CreateReviewRequest request, CancellationToken ct)
    {
        var validation = ValidateStarsAndComment(request.Stars, request.Comment);
        if (validation is not null)
            return ReviewResult<MyReviewDto>.Invalid(validation);

        var reservation = await reservations.GetByIdAsync(request.ReservationId, ct);
        if (reservation is null)
            return ReviewResult<MyReviewDto>.NotFound();

        if (reservation.StudentId != studentId)
            return ReviewResult<MyReviewDto>.Forbidden();

        if (!CanReview(reservation.Status, reservation.Slot.EndAt, DateTime.UtcNow))
            return ReviewResult<MyReviewDto>.Invalid(ReviewErrors.NotEligible);

        if (await reviews.GetByReservationAsync(request.ReservationId, ct) is not null)
            return ReviewResult<MyReviewDto>.Conflict(ReviewErrors.AlreadyExists);

        var now = DateTime.UtcNow;
        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            TutorId = reservation.Slot.TutorId,
            StudentId = studentId,
            Stars = request.Stars,
            Comment = NormalizeComment(request.Comment),
            CreatedAt = now,
        };

        await reviews.AddAsync(review, ct);
        await RecalculateTutorRatingAsync(review.TutorId, ct);

        return ReviewResult<MyReviewDto>.Created(ToMyDto(review));
    }

    /// <summary>Edita una reseña propia dentro de la ventana de 24 h.</summary>
    public async Task<ReviewResult<MyReviewDto>> UpdateAsync(
        Guid reviewId, Guid studentId, UpdateReviewRequest request, CancellationToken ct)
    {
        var validation = ValidateStarsAndComment(request.Stars, request.Comment);
        if (validation is not null)
            return ReviewResult<MyReviewDto>.Invalid(validation);

        var review = await reviews.GetByIdAsync(reviewId, ct);
        if (review is null)
            return ReviewResult<MyReviewDto>.NotFound();

        if (review.StudentId != studentId)
            return ReviewResult<MyReviewDto>.Forbidden();

        var now = DateTime.UtcNow;
        if (now > review.CreatedAt.AddHours(EditWindowHours))
            return ReviewResult<MyReviewDto>.Conflict(ReviewErrors.EditWindowExpired);

        review.Stars = request.Stars;
        review.Comment = NormalizeComment(request.Comment);
        review.UpdatedAt = now;

        await reviews.UpdateAsync(review, ct);
        await RecalculateTutorRatingAsync(review.TutorId, ct);

        return ReviewResult<MyReviewDto>.Found(ToMyDto(review));
    }

    /// <summary>Reseñas escritas por el estudiante autenticado (panel /estudiante/reservas).</summary>
    public async Task<IReadOnlyList<MyReviewDto>> GetMineAsync(Guid studentId, CancellationToken ct)
    {
        var items = await reviews.GetByStudentAsync(studentId, ct);
        return items.Select(ToMyDto).ToList();
    }

    /// <summary>Reseñas públicas de un tutor, paginadas (perfil /tutores/[id]).</summary>
    public async Task<PagedResult<ReviewDto>> GetByTutorAsync(
        Guid tutorId, int page, int pageSize, CancellationToken ct)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 10 : pageSize;

        var (items, totalCount) = await reviews.GetByTutorAsync(tutorId, page, pageSize, ct);
        var dtos = items.Select(r => new ReviewDto(
            r.Id,
            r.TutorId,
            r.Stars,
            r.Comment,
            DisplayName(r.Student?.FullName),
            r.CreatedAt,
            r.UpdatedAt)).ToList();

        return new PagedResult<ReviewDto>(dtos, page, pageSize, totalCount);
    }

    /// <summary>
    /// Recalcula <c>tutors.rating</c> y <c>tutors.reviews</c> desde las reseñas reales.
    /// Idempotente: si el tutor no existe, no hace nada.
    /// </summary>
    private async Task RecalculateTutorRatingAsync(Guid tutorId, CancellationToken ct)
    {
        var tutor = await tutors.GetByIdAsync(tutorId, ct);
        if (tutor is null) return;

        var (average, count) = await reviews.GetStatsAsync(tutorId, ct);
        tutor.Rating = count == 0 ? 0m : average;
        tutor.Reviews = count;

        await tutors.UpdateAsync(tutor, ct);
    }

    /// <summary>Valida estrellas y comentario; devuelve el código de error o null si es válido.</summary>
    private static string? ValidateStarsAndComment(int stars, string? comment)
    {
        if (stars is < MinStars or > MaxStars)
            return ReviewErrors.ValidationFailed;

        if (comment is not null && comment.Trim().Length is > 0 and < MinCommentLength)
            return ReviewErrors.ValidationFailed;

        if (comment is not null && comment.Trim().Length > MaxCommentLength)
            return ReviewErrors.ValidationFailed;

        return null;
    }

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    /// <summary>
    /// Nombre abreviado del autor: primer nombre + inicial del segundo ("Mariana C.").
    /// El nombre completo nunca se expone en el contrato público.
    /// </summary>
    public static string DisplayName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "Estudiante";

        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return parts.Length switch
        {
            0 => "Estudiante",
            1 => parts[0],
            _ => $"{parts[0]} {char.ToUpperInvariant(parts[1][0])}.",
        };
    }

    private static MyReviewDto ToMyDto(Review review) =>
        new(review.Id, review.ReservationId, review.TutorId, review.Stars,
            review.Comment, review.CreatedAt, review.UpdatedAt);
}
