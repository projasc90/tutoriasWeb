namespace AuraLearn.Domain.Enums;

/// <summary>Motivo de un movimiento del monedero del estudiante.</summary>
public enum WalletEntryReason
{
    /// <summary>Crédito por cancelación con ≥12 h de anticipación.</summary>
    CancellationCredit = 1,

    /// <summary>Débito por pagar una reserva con saldo del monedero (monto negativo; ADR-006).</summary>
    WalletPayment = 2,

    /// <summary>Liquidación al tutor al concluir la sesión (monto positivo; retención hasta cerrar).</summary>
    TutorPayout = 3,

    /// <summary>
    /// Débito del monedero del tutor al girarle por SINPE lo ya devengado
    /// (monto negativo; agrupa una o varias sesiones completadas).
    /// </summary>
    PayoutTransfer = 4,

    /// <summary>
    /// Reembolso al estudiante porque **el tutor** canceló una sesión ya pagada.
    /// Se separa de <see cref="CancellationCredit"/> para que la auditoría distinga
    /// la cancelación del estudiante de la imputable al tutor: esta no depende de la
    /// anticipación ni aplica la ventana de 12 h, porque la causa no es del estudiante.
    /// </summary>
    TutorCancellationRefund = 5,
}
