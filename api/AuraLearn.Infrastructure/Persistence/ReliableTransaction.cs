using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Ejecuta una transacción explícita sobre la <see cref="Microsoft.EntityFrameworkCore.Storage.IExecutionStrategy"/>
/// del contexto.
///
/// Con <c>EnableRetryOnFailure</c> (Program.cs) EF instala
/// <c>NpgsqlRetryingExecutionStrategy</c>, y esa estrategia **rechaza** cualquier
/// operación dentro de un <c>BeginTransactionAsync()</c> abierto a mano:
/// <c>InvalidOperationException: "… does not support user-initiated transactions"</c>.
/// Ese error llegaba al cliente como 500 opaco en reservar, pagar con monedero,
/// completar sesión, guardar disponibilidad y crear giros.
///
/// Envolver el bloque en la estrategia lo vuelve reintentable como una unidad:
/// si el commit falla por un corte transitorio con Neon, se repite el bloque
/// completo en vez de dejar un estado a medias.
///
/// <para>
/// Una colisión de constraint (p. ej. el índice único parcial
/// <c>ux_reservations_active_slot</c>) **no** es transitoria: el
/// <c>catch</c> debe capturarse dentro del delegado, no aquí, para no reintentar
/// la misma colisión tres veces.
/// </para>
/// </summary>
internal static class ReliableTransaction
{
    /// <summary>
    /// Ejecuta <paramref name="operation"/> dentro de una transacción reintentable
    /// y confirma. Si la operación lanza, la transacción se revierte.
    /// </summary>
    public static Task<T> RunAsync<T>(
        AuraLearnDbContext db,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct)
        => db.Database.CreateExecutionStrategy().ExecuteAsync(
            async strategyCt =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(strategyCt);
                var result = await operation(strategyCt);
                await tx.CommitAsync(strategyCt);
                return result;
            },
            ct);

    /// <summary>
    /// Igual que <see cref="RunAsync{T}"/>, pero cuando la conexión se cae justo
    /// durante el commit el estado es desconocido. EF vuelve a ejecutar el bloque;
    /// <paramref name="verifySucceeded"/> comprueba si la escritura ya se había
    /// aplicado para no duplicar el asiento (regla del skill SINPE).
    /// </summary>
    public static Task<T> RunOnceAsync<T>(
        AuraLearnDbContext db,
        Func<CancellationToken, Task<T>> operation,
        Func<CancellationToken, Task<bool>> verifySucceeded,
        CancellationToken ct)
        => db.Database.CreateExecutionStrategy().ExecuteInTransactionAsync(
            operation,
            verifySucceeded,
            ct);

    /// <summary>
    /// Variante para escrituras que la BD puede **rechazar por diseño** (choque del
    /// índice único parcial <c>ux_reservations_active_slot</c>, violación de un
    /// constraint): la transacción se revierte y se devuelve
    /// <paramref name="rejected"/> en lugar de propagar la excepción como 500.
    ///
    /// El <c>catch</c> va **dentro** del bloque reintentable a propósito: una
    /// colisión no es un fallo transitorio y no debe reintentarse tres veces.
    /// </summary>
    public static Task<TResult> RunAllowingRejectionAsync<TResult>(
        AuraLearnDbContext db,
        Func<CancellationToken, Task<TResult>> operation,
        TResult rejected,
        CancellationToken ct,
        Action<DbUpdateException>? onRejected = null)
        => db.Database.CreateExecutionStrategy().ExecuteAsync(
            async strategyCt =>
            {
                // Un reintento tras un fallo transitorio encuentra las entidades del
                // intento anterior todavía rastreadas; se parte de cero para que el
                // delegado pueda reinsertarlas.
                db.ChangeTracker.Clear();

                await using var tx = await db.Database.BeginTransactionAsync(strategyCt);
                try
                {
                    var result = await operation(strategyCt);
                    await tx.CommitAsync(strategyCt);
                    return result;
                }
                catch (DbUpdateException ex)
                {
                    await tx.RollbackAsync(strategyCt);
                    db.ChangeTracker.Clear();
                    onRejected?.Invoke(ex);
                    return rejected;
                }
            },
            ct);
}
