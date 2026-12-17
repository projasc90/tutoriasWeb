using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;
namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto ITutorRepository con EF Core.
/// Lecturas con AsNoTracking y proyección mínima; paginación en SQL.
/// </summary>
public class TutorRepository(AuraLearnDbContext db) : ITutorRepository
{
    public async Task<(IReadOnlyList<Tutor> Items, int TotalCount)> SearchAsync(
        Application.Interfaces.TutorSearchCriteria criteria, CancellationToken ct)
    {
        var query = db.Tutors
            .AsNoTracking()
            .Where(t => t.VerificationStatus == VerificationStatus.Verified)
            // Un tutor con la cuenta desactivada desaparece del catálogo: su
            // perfil no debe seguir siendo reservable (ADR-020). Los tutores del
            // seed no tienen usuario vinculado (UserId null) y se listan igual.
            .Where(t => t.UserId == null
                     || db.Users.Any(u => u.Id == t.UserId && u.IsActive));

        if (!string.IsNullOrWhiteSpace(criteria.Query))
        {
            var q = criteria.Query.Trim().ToLower();
            query = query.Where(t =>
                t.Name.ToLower().Contains(q) ||
                t.Subjects.Any(s => s.ToLower().Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Institution) && criteria.Institution != "Todas")
            query = query.Where(t => t.Institutions.Contains(criteria.Institution));

        if (criteria.MinRating.HasValue)
            query = query.Where(t => t.Rating >= criteria.MinRating.Value);

        if (criteria.PriceMinCrc.HasValue)
            query = query.Where(t => t.PriceCrc >= criteria.PriceMinCrc.Value);

        if (criteria.PriceMaxCrc.HasValue)
            query = query.Where(t => t.PriceCrc <= criteria.PriceMaxCrc.Value);

        // Disponibilidad: se evalúa contra slots reales y libres, no contra una
        // columna inventada. Las ventanas son las del estudiante (hora de Costa
        // Rica): «Hoy» es hoy en CR aunque el tutor esté en otra zona, que es lo
        // que el usuario entiende al pulsar el filtro.
        if (AvailabilityWindow.TryCreate(criteria.Availability, DateTime.UtcNow, out var window))
        {
            query = query.Where(t => db.Slots.Any(s =>
                s.TutorId == t.Id &&
                s.StartAt >= window.FromUtc &&
                s.StartAt < window.ToUtc &&
                !db.Reservations.Any(r =>
                    r.SlotId == s.Id &&
                    (r.Status == ReservationStatus.PendingPayment ||
                     r.Status == ReservationStatus.Confirmed))));
        }

        var totalCount = await query.CountAsync(ct);

        // Tutores con reseñas reales primero: el catálogo no debe abrirse con
        // tarjetas "Nuevo" (rating 0) por encima de tutores ya calificados.
        var items = await query
            .OrderByDescending(t => t.Reviews > 0)
            .ThenByDescending(t => t.Rating)
            .ThenByDescending(t => t.Reviews)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<Tutor?> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
        await db.Tutors.FirstOrDefaultAsync(t => t.UserId == userId, ct);

    public async Task<Tutor?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Tutors.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<Tutor>> GetPendingAsync(CancellationToken ct) =>
        await db.Tutors.AsNoTracking()
            .Where(t => t.VerificationStatus == VerificationStatus.PendingReview)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(Tutor tutor, CancellationToken ct)
    {
        db.Tutors.Add(tutor);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Tutor tutor, CancellationToken ct)
    {
        db.Tutors.Update(tutor);
        await db.SaveChangesAsync(ct);
    }

    public async Task<(IReadOnlyList<AdminTutorRow> Items, int TotalCount)> SearchForAdminAsync(
        AdminTutorSearchCriteria criteria, CancellationToken ct)
    {
        // Join con el usuario dueño: el panel necesita su email y estado de
        // cuenta aunque el tutor del seed demo no tenga usuario vinculado.
        var query =
            from t in db.Tutors.AsNoTracking()
            join u in db.Users.AsNoTracking() on t.UserId equals (Guid?)u.Id into owners
            from u in owners.DefaultIfEmpty()
            select new
            {
                Tutor = t,
                Email = u != null ? u.Email : "",
                IsActive = u == null || u.IsActive,
            };

        if (criteria.VerificationStatus is not null)
            query = query.Where(x => x.Tutor.VerificationStatus == criteria.VerificationStatus);

        if (criteria.IsActive is not null)
            query = query.Where(x => x.IsActive == criteria.IsActive);

        if (!string.IsNullOrWhiteSpace(criteria.Query))
        {
            var q = criteria.Query.Trim().ToLower();
            query = query.Where(x =>
                x.Tutor.Name.ToLower().Contains(q) ||
                x.Email.ToLower().Contains(q) ||
                x.Tutor.Subjects.Any(s => s.ToLower().Contains(q)));
        }

        var totalCount = await query.CountAsync(ct);

        var page = await query
            .OrderByDescending(x => x.Tutor.VerificationStatus == VerificationStatus.Verified)
            .ThenBy(x => x.Tutor.Name)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(x => new
            {
                x.Tutor,
                x.Email,
                x.IsActive,
                // El vínculo real de la sesión es Slot.TutorId (Reservation no tiene FK al tutor).
                CompletedSessions = db.Reservations.Count(r =>
                    r.Status == ReservationStatus.Completed &&
                    db.Slots.Any(s => s.Id == r.SlotId && s.TutorId == x.Tutor.Id)),
                // Créditos TutorPayout aún sin liquidar (el total del giro sale de aquí).
                PendingPayoutCrc = x.Tutor.UserId == null
                    ? 0
                    : db.WalletEntries
                        .Where(w => w.UserId == x.Tutor.UserId
                                 && w.Reason == WalletEntryReason.TutorPayout
                                 && w.PayoutBatchId == null)
                        .Sum(w => (int?)w.AmountCrc) ?? 0,
            })
            .ToListAsync(ct);

        var items = page
            .Select(x => new AdminTutorRow(
                x.Tutor, x.Email, x.IsActive, x.CompletedSessions, x.PendingPayoutCrc))
            .ToList();

        return (items, totalCount);
    }

    /// <summary>
    /// Misma proyección que el listado, acotada a un tutor: la edición la usa
    /// para devolver los datos y métricas reales tras guardar.
    /// </summary>
    public async Task<AdminTutorRow?> GetForAdminAsync(Guid tutorId, CancellationToken ct) =>
        await (
            from t in db.Tutors.AsNoTracking()
            join u in db.Users.AsNoTracking() on t.UserId equals (Guid?)u.Id into owners
            from u in owners.DefaultIfEmpty()
            where t.Id == tutorId
            select new AdminTutorRow(
                t,
                u != null ? u.Email : "",
                u == null || u.IsActive,
                db.Reservations.Count(r =>
                    r.Status == ReservationStatus.Completed &&
                    db.Slots.Any(s => s.Id == r.SlotId && s.TutorId == t.Id)),
                t.UserId == null
                    ? 0
                    : db.WalletEntries
                        .Where(w => w.UserId == t.UserId
                                 && w.Reason == WalletEntryReason.TutorPayout
                                 && w.PayoutBatchId == null)
                        .Sum(w => (int?)w.AmountCrc) ?? 0))
            .FirstOrDefaultAsync(ct);
}
