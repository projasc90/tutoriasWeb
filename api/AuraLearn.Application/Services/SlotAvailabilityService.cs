using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Services;

/// <summary>
/// Caso de uso de disponibilidad (ADR-005, ensure-ahead): antes de consultar los
/// slots de un tutor —o del catálogo—, genera y persiste de forma idempotente los
/// slots faltantes del horario de negocio CR en el rango pedido.
/// La generación pura vive en <see cref="SlotGenerationService"/>; la persistencia
/// (pre-consulta + inserción por lotes tolerante a carreras) en SlotRepository.
/// </summary>
public class SlotAvailabilityService(ISlotRepository slots)
{
    /// <summary>
    /// Ensure-ahead en [from, to) UTC para los tutores dados.
    /// Recorta el inicio al presente: nunca genera slots en el pasado.
    /// Recorta el fin a <see cref="SlotGenerationService.MaxWindowDays"/>: el rango
    /// viene de la query string en un endpoint anónimo, así que un <c>to</c> lejano
    /// materializaría millones de slots en memoria (ERR-BE-014).
    /// Devuelve todos los slots existentes del rango, ordenados por inicio.
    /// </summary>
    public async Task<IReadOnlyList<Slot>> EnsureAheadAsync(
        IReadOnlyList<Guid> tutorIds, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        if (tutorIds.Count == 0)
            return [];

        var now = DateTime.UtcNow;
        var from = fromUtc < now ? now : fromUtc;
        var maxTo = now.AddDays(SlotGenerationService.MaxWindowDays);
        var to = toUtc > maxTo ? maxTo : toUtc;

        if (from >= to)
            return [];

        return await slots.EnsureAheadInRangeAsync(tutorIds, from, to, ct);
    }

    /// <summary>
    /// Slots del rango que un estudiante puede reservar de verdad: ensure-ahead +
    /// descarte de las horas con reserva que bloquea el slot.
    ///
    /// Antes el selector pintaba todos los slots y el conflicto aparecía al enviar
    /// (409). El descarte va aquí y no en el cliente para que el conteo «libres»
    /// sea real y para no exponer horarios que las reglas de exclusividad van a
    /// rechazar. Los estados terminales (<c>Expired</c>, <c>Cancelled</c>,
    /// <c>Rejected</c>, <c>Completed</c>) no bloquean: esas horas vuelven a ofrecerse.
    /// </summary>
    public async Task<IReadOnlyList<Slot>> GetBookableAsync(
        IReadOnlyList<Guid> tutorIds, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var all = await EnsureAheadAsync(tutorIds, fromUtc, toUtc, ct);
        if (all.Count == 0)
            return all;

        var taken = await slots.GetUnavailableSlotIdsAsync(all.Select(s => s.Id).ToList(), ct);
        if (taken.Count == 0)
            return all;

        var takenSet = taken.ToHashSet();
        return all.Where(s => !takenSet.Contains(s.Id)).ToList();
    }
}
