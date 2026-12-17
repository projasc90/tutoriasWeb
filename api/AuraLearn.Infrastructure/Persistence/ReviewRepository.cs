using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto IReviewRepository con EF Core.
/// Lecturas con AsNoTracking y paginación resuelta en SQL.
/// </summary>
public class ReviewRepository(AuraLearnDbContext db) : IReviewRepository
{
    public async Task AddAsync(Review review, CancellationToken ct)
    {
        db.Reviews.Add(review);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Review review, CancellationToken ct)
    {
        db.Reviews.Update(review);
        await db.SaveChangesAsync(ct);
    }

    public async Task<Review?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Reviews
            .Include(r => r.Student)
            .Include(r => r.Reservation).ThenInclude(x => x.Slot)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<Review?> GetByReservationAsync(Guid reservationId, CancellationToken ct) =>
        await db.Reviews
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId, ct);

    public async Task<IReadOnlyList<Review>> GetByStudentAsync(Guid studentId, CancellationToken ct) =>
        await db.Reviews
            .AsNoTracking()
            .Include(r => r.Tutor)
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<Review> Items, int TotalCount)> GetByTutorAsync(
        Guid tutorId, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Reviews
            .AsNoTracking()
            .Include(r => r.Student)
            .Where(r => r.TutorId == tutorId);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<(decimal Average, int Count)> GetStatsAsync(Guid tutorId, CancellationToken ct)
    {
        var query = db.Reviews.AsNoTracking().Where(r => r.TutorId == tutorId);
        var count = await query.CountAsync(ct);
        if (count == 0) return (0m, 0);

        // Promedio en SQL con 2 decimales (misma precisión que tutors.rating)
        var average = await query.AverageAsync(r => (double)r.Stars, ct);
        return (Math.Round((decimal)average, 2, MidpointRounding.AwayFromZero), count);
    }

    /// <inheritdoc />
    public async Task<(decimal Average, int Count)> GetPlatformStatsAsync(CancellationToken ct)
    {
        var query = db.Reviews.AsNoTracking();
        var count = await query.CountAsync(ct);
        if (count == 0) return (0m, 0);

        var average = await query.AverageAsync(r => (double)r.Stars, ct);
        return (Math.Round((decimal)average, 2, MidpointRounding.AwayFromZero), count);
    }
}
