namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Fila de ingreso de la plataforma (genérica para las dos fuentes: cargo fijo de
/// servicio y comisión porcentual). El servicio es quien la etiqueta.
/// </summary>
/// <param name="ReservationId">Reserva que originó el ingreso.</param>
/// <param name="TutorId">Tutor de la sesión (agrupación del informe).</param>
/// <param name="TutorName">Nombre del tutor al momento de la consulta.</param>
/// <param name="StudentName">Estudiante que pagó.</param>
/// <param name="OccurredAt">Cuándo se reconoció el ingreso (UTC): cobro para el cargo, cierre de sesión para la comisión.</param>
/// <param name="SessionPriceCrc">Precio del tutor de esa sesión/bloque (sin cargo).</param>
/// <param name="AmountCrc">Ingreso real de la plataforma por esa fila.</param>
public record PlatformRevenueRow(
    Guid ReservationId,
    Guid TutorId,
    string TutorName,
    string StudentName,
    DateTime OccurredAt,
    int SessionPriceCrc,
    int AmountCrc);

/// <summary>
/// Puerto de lectura del informe de ingresos de la plataforma.
///
/// Son dos fuentes distintas y no se pueden sumar en una sola consulta sin
/// duplicar filas: el <b>cargo fijo</b> se reconoce al confirmar el pago
/// (<c>reservations.confirmed_at</c>, snapshot en <c>platform_fee_crc</c>) y la
/// <b>comisión porcentual</b> al completar la sesión (asiento del ledger con
/// <c>Reason = TutorPayout</c>). La resta <c>PriceCrc - neto</c> es la comisión y
/// coincide con la que aplicó el servicio al liquidar, sin recalcularla con la
/// tasa vigente hoy (los porcentajes nunca se aplican retroactivamente).
/// </summary>
public interface IPlatformRevenueRepository
{
    /// <summary>Cargos fijos cobrados en la ventana (UTC, to exclusivo).</summary>
    Task<IReadOnlyList<PlatformRevenueRow>> GetFeeIncomeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct);

    /// <summary>Comisiones porcentuales reconocidas en la ventana (UTC, to exclusivo).</summary>
    Task<IReadOnlyList<PlatformRevenueRow>> GetCommissionIncomeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct);
}
