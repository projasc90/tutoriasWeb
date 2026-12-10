using AuraLearn.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuraLearn.Infrastructure.Persistence;

/// <summary>
/// Persistencia del cierre de pizarra. Una fila por sala: el log de trazos vive en
/// un `jsonb` (ver <see cref="WhiteboardSession"/>) y nunca se consulta por campo.
/// </summary>
public sealed class WhiteboardSessionRepository(AuraLearnDbContext db) : AuraLearn.Application.Interfaces.IWhiteboardSessionRepository
{
    public Task<WhiteboardSession?> GetByRoomAsync(string roomId, CancellationToken ct) =>
        db.WhiteboardSessions.FirstOrDefaultAsync(s => s.RoomId == roomId, ct);

    public async Task AddAsync(WhiteboardSession session, CancellationToken ct)
    {
        db.WhiteboardSessions.Add(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(WhiteboardSession session, CancellationToken ct)
    {
        db.WhiteboardSessions.Update(session);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Sondea la tabla. El `catch` es deliberado: si la migración no está aplicada,
    /// PostgreSQL responde `42P01` (undefined_table) y aquí eso es un «no» legítimo,
    /// no un fallo. No abre transacción propia, así que la conexión queda usable.
    /// </summary>
    public async Task<bool> IsAvailableAsync(CancellationToken ct)
    {
        try
        {
            await db.WhiteboardSessions.AnyAsync(ct);
            return true;
        }
        catch (Npgsql.PostgresException)
        {
            return false;
        }
    }
}
