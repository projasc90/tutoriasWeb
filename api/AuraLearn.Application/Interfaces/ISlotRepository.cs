using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto de acceso a datos de slots (implementado por Infrastructure).</summary>
public interface ISlotRepository
{
    /// <summary>Slots de un tutor en un rango [from, to) UTC, ordenados por inicio.</summary>
    Task<IReadOnlyList<Slot>> GetByTutorInRangeAsync(Guid tutorId, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>Slots de varios tutores en un rango (para el próximo cupo del catálogo).</summary>
    Task<IReadOnlyList<Slot>> GetByTutorsInRangeAsync(IReadOnlyList<Guid> tutorIds, DateTime from, DateTime to, CancellationToken ct);

    /// <summary>Obtiene un slot por id (con su tutor, para validar precio/estado).</summary>
    Task<Slot?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Ensure-ahead del rango: genera los slots faltantes del horario de negocio
    /// para los tutores dados (idempotencia garantizada por el índice único
    /// (tutor_id, start_at)), persiste los nuevos y devuelve todos los slots
    /// del rango, ordenados por inicio.
    /// </summary>
    Task<IReadOnlyList<Slot>> EnsureAheadInRangeAsync(
        IReadOnlyList<Guid> tutorIds, DateTime fromUtc, DateTime toUtc, CancellationToken ct);

    /// <summary>Primer slot futuro disponible de un tutor (para NextSlotAt del catálogo).</summary>
    Task<DateTime?> GetNextAvailableStartAsync(Guid tutorId, DateTime nowUtc, CancellationToken ct);

    /// <summary>
    /// Ids de los slots que ya <b>no</b> se pueden reservar porque tienen una
    /// reserva que bloquea el horario (<c>PendingPayment</c> o <c>Confirmed</c>:
    /// la misma condición del índice único parcial <c>ux_reservations_active_slot</c>).
    ///
    /// Se consulta con la lista de slots a mostrar y el resultado se resta en el
    /// servicio: así el selector no ofrece horas que el POST rechazaría con 409.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetUnavailableSlotIdsAsync(
        IReadOnlyList<Guid> slotIds, CancellationToken ct);
}
