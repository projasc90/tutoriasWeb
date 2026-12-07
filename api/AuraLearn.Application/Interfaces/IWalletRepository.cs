using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>Puerto de acceso al monedero del estudiante (implementado por Infrastructure).</summary>
public interface IWalletRepository
{
    /// <summary>Saldo total del usuario (suma de AmountCrc).</summary>
    Task<int> GetBalanceAsync(Guid userId, CancellationToken ct);

    Task AddAsync(WalletEntry entry, CancellationToken ct);

    /// <summary>
    /// Débito atómico y race-safe (ADR-006): bloquea la fila del usuario (FOR UPDATE),
    /// calcula el saldo dentro de la transacción y registra el movimiento negativo solo
    /// si el saldo alcanza. Devuelve false si el saldo es insuficiente (sin efectos).
    /// </summary>
    Task<bool> TryDebitAsync(Guid userId, int amountCrc, Guid reservationId, CancellationToken ct);

    /// <summary>
    /// Débito dentro de una transacción ya abierta por el llamador (persistencia del
    /// bloque de reservas). No abre transacción propia ni la confirma: el <c>FOR UPDATE</c>
    /// y el <c>SUM</c> quedan en la transacción de quien invoca, que decide el commit.
    ///
    /// <paramref name="reservationId"/> es nullable porque la FK a <c>reservations</c>
    /// es Restrict: un asiento sin ancla es válido, y el bloque lo liga a su primera
    /// reserva cuando ya existe la fila.
    /// </summary>
    Task<bool> TryDebitInCurrentTransactionAsync(
        Guid userId, int amountCrc, Guid? reservationId, CancellationToken ct);

    /// <summary>
    /// ¿Existe ya el crédito <c>TutorPayout</c> de esta reserva? Es el guard de
    /// idempotencia de «Completar sesión»: dos clics concurrentes no deben
    /// acreditar dos veces. El índice único parcial en BD es el guardián real.
    /// </summary>
    Task<bool> HasTutorPayoutAsync(Guid reservationId, CancellationToken ct);
}
