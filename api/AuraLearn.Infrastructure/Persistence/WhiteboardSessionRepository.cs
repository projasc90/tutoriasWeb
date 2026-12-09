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
}
