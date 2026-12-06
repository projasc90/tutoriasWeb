using AuraLearn.Application.Dto;
using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Criterios de búsqueda del catálogo de tutores.</summary>
/// <param name="Availability">
/// Disponibilidad derivada de slots reales: <c>Cualquiera</c> | <c>Hoy</c> |
/// <c>Esta semana</c> | <c>Fines de semana</c>. Null = sin filtro.
/// </param>
public record TutorSearchCriteria(
    string? Query,
    string? Institution,
    decimal? MinRating,
    int? PriceMinCrc,
    int? PriceMaxCrc,
    int Page,
    int PageSize,
    string? Availability = null);

/// <summary>Puerto de acceso a datos de tutores (implementado por Infrastructure).</summary>
public interface ITutorRepository
{
    Task<(IReadOnlyList<Tutor> Items, int TotalCount)> SearchAsync(
        TutorSearchCriteria criteria, CancellationToken ct);

    /// <summary>Postulación del usuario autenticado (o null si nunca postuló).</summary>
    Task<Tutor?> GetByUserIdAsync(Guid userId, CancellationToken ct);

    /// <summary>Postulación por id (para la decisión del admin).</summary>
    Task<Tutor?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Postulaciones pendientes de revisión (cola del admin).</summary>
    Task<IReadOnlyList<Tutor>> GetPendingAsync(CancellationToken ct);

    Task AddAsync(Tutor tutor, CancellationToken ct);

    Task UpdateAsync(Tutor tutor, CancellationToken ct);

    /// <summary>
    /// Listado paginado de tutores para el panel Admin (sin depender del estado
    /// de verificación ni del catálogo público).
    /// </summary>
    Task<(IReadOnlyList<AdminTutorRow> Items, int TotalCount)> SearchForAdminAsync(
        AdminTutorSearchCriteria criteria, CancellationToken ct);

    /// <summary>
    /// Fila completa de un tutor para el panel Admin (con email, estado de cuenta
    /// y métricas), o null si no existe. La usa la edición para devolver el
    /// estado real tras guardar.
    /// </summary>
    Task<AdminTutorRow?> GetForAdminAsync(Guid tutorId, CancellationToken ct);
}

/// <summary>
/// Proyección de un tutor para el panel Admin: el tutor, su usuario dueño y las
/// métricas que el panel muestra (sesiones completadas y monto pendiente de girar).
/// </summary>
/// <param name="Email">Email del usuario dueño; vacío si el tutor del seed no tiene usuario.</param>
/// <param name="IsActive">Estado de la cuenta; true en tutores sin usuario vinculado.</param>
/// <param name="PendingPayoutCrc">
/// Suma de los créditos <c>TutorPayout</c> del ledger del tutor que aún no forman
/// parte de una liquidación. Se calcula en SQL para no traer el ledger entero.
/// </param>
public record AdminTutorRow(
    Tutor Tutor,
    string Email,
    bool IsActive,
    int CompletedSessions,
    int PendingPayoutCrc);
