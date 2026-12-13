using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Consultas del informe de ingresos de la plataforma (solo lectura).
///
/// Las dos fuentes son deliberadamente independientes: el cargo fijo vive en la
/// reserva (snapshot al cobrar) y la comisión porcentual solo existe como
/// diferencia entre el precio y el neto acreditado al tutor en el ledger. Unirlas
/// en una consulta única obligaría a un FULL JOIN sobre filas que no siempre
/// existen (muchas reservas tienen cargo fijo pero aún no están completadas).
/// </summary>
public class PlatformRevenueRepository(AuraLearnDbContext db) : IPlatformRevenueRepository
{
    public async Task<IReadOnlyList<PlatformRevenueRow>> GetFeeIncomeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var query =
            from r in db.Reservations.AsNoTracking()
            join s in db.Slots.AsNoTracking() on r.SlotId equals s.Id
            join t in db.Tutors.AsNoTracking() on s.TutorId equals t.Id
            join student in db.Users.AsNoTracking() on r.StudentId equals student.Id
            // Un cargo fijo existe desde que el pago se confirma (monedero o aprobación
            // del Admin) y no se devuelve en ninguna cancelación, así que se cuenta por
            // confirmed_at sin mirar el estado actual de la reserva.
            where r.PlatformFeeCrc > 0
               && r.ConfirmedAt != null
               && r.ConfirmedAt >= fromUtc
               && r.ConfirmedAt < toUtc
            orderby r.ConfirmedAt descending
            select new PlatformRevenueRow(
                r.Id,
                t.Id,
                t.Name,
                student.FullName,
                r.ConfirmedAt!.Value,
                r.PriceCrc,
                r.PlatformFeeCrc);

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PlatformRevenueRow>> GetCommissionIncomeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var query =
            from w in db.WalletEntries.AsNoTracking()
            join r in db.Reservations.AsNoTracking() on w.ReservationId equals (Guid?)r.Id
            join s in db.Slots.AsNoTracking() on r.SlotId equals s.Id
            join t in db.Tutors.AsNoTracking() on s.TutorId equals t.Id
            join student in db.Users.AsNoTracking() on r.StudentId equals student.Id
            // El asiento del neto es la prueba de la comisión aplicada: se reconoce el
            // ingreso cuando el tutor completa la sesión, no al reservar.
            where w.Reason == WalletEntryReason.TutorPayout
               && w.AmountCrc > 0
               && w.CreatedAt >= fromUtc
               && w.CreatedAt < toUtc
            orderby w.CreatedAt descending
            select new PlatformRevenueRow(
                r.Id,
                t.Id,
                t.Name,
                student.FullName,
                w.CreatedAt,
                r.PriceCrc,
                r.PriceCrc - w.AmountCrc);

        return await query.ToListAsync(ct);
    }
}
