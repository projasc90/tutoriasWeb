using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Implementación del puerto IBookingRulesRepository usando EF Core.
/// Upsert sobre la fila única (id fijo <see cref="BookingRules.SingletonId"/>).
/// </summary>
public class BookingRulesRepository(AuraLearnDbContext db) : IBookingRulesRepository
{
    public async Task<BookingRules?> GetAsync(CancellationToken ct)
    {
        return await db.BookingRules
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpsertAsync(BookingRules rules, CancellationToken ct)
    {
        rules.Id = BookingRules.SingletonId;

        var existing = await db.BookingRules.FirstOrDefaultAsync(ct);
        if (existing is null)
        {
            db.BookingRules.Add(rules);
        }
        else
        {
            // Copia sobre la entidad tracked para evitar conflicto de tracking.
            //
            // `SetValues` copia **todas** las propiedades escalares por nombre, en
            // vez de una lista escrita a mano: con la lista manual, añadir un campo
            // a la entidad no lo guardaba y el PUT respondía 200 con el valor
            // mientras el GET siguiente lo devolvía null (pasó con
            // `platform_fee_crc`/`platform_fee_description` en 0.45.0). No volver a
            // enumerar propiedades aquí.
            db.Entry(existing).CurrentValues.SetValues(rules);
        }

        await db.SaveChangesAsync(ct);
    }
}
