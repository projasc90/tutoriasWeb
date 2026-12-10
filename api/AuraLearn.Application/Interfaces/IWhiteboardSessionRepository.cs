using AuraLearn.Domain.Entities;

namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Puerto de persistencia del cierre de pizarra. Es el **único** camino por el que
/// los datos del lienzo llegan a PostgreSQL: el transporte realtime nunca escribe
/// en la base.
/// </summary>
public interface IWhiteboardSessionRepository
{
    /// <summary>Sesión ya cerrada de una sala (clave de idempotencia de `finalize`).</summary>
    Task<WhiteboardSession?> GetByRoomAsync(string roomId, CancellationToken ct);

    Task AddAsync(WhiteboardSession session, CancellationToken ct);

    /// <summary>
    /// Reemplaza el log de una sesión existente. Solo se usa cuando llega más
    /// información que la guardada (cierre brusco recuperado desde el checkpoint).
    /// </summary>
    Task UpdateAsync(WhiteboardSession session, CancellationToken ct);

    /// <summary>
    /// ¿La tabla existe y es consultable? Lo usa el diagnóstico de Admin: sin la
    /// migración aplicada, «Guardar pizarra» falla con un 500 opaco mientras el
    /// transporte (RTDB) funciona perfectamente, y esa combinación despista.
    /// </summary>
    Task<bool> IsAvailableAsync(CancellationToken ct);
}
