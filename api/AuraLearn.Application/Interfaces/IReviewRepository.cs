using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto de acceso a datos de reseñas (implementado por Infrastructure).</summary>
public interface IReviewRepository
{
    Task AddAsync(Review review, CancellationToken ct);

    Task UpdateAsync(Review review, CancellationToken ct);

    Task<Review?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Reseña de una reserva concreta (invariante: 0 o 1).</summary>
    Task<Review?> GetByReservationAsync(Guid reservationId, CancellationToken ct);

    /// <summary>Reseñas escritas por un estudiante (incluye el tutor para mostrar su nombre).</summary>
    Task<IReadOnlyList<Review>> GetByStudentAsync(Guid studentId, CancellationToken ct);

    /// <summary>Reseñas públicas de un tutor, paginadas y más recientes primero.</summary>
    Task<(IReadOnlyList<Review> Items, int TotalCount)> GetByTutorAsync(
        Guid tutorId, int page, int pageSize, CancellationToken ct);

    /// <summary>Promedio y conteo reales de un tutor (fuente del rating denormalizado).</summary>
    Task<(decimal Average, int Count)> GetStatsAsync(Guid tutorId, CancellationToken ct);

    /// <summary>
    /// Promedio y conteo de <b>todas</b> las reseñas de la plataforma. Alimenta el
    /// badge de calificación de la portada: cada reseña pesa igual, no cada tutor.
    /// </summary>
    Task<(decimal Average, int Count)> GetPlatformStatsAsync(CancellationToken ct);
}
