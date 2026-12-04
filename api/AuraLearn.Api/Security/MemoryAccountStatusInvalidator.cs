using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using Microsoft.Extensions.Caching.Memory;

namespace AuraLearn.Api.Security;

/// <summary>
/// Implementación de <see cref="IAccountStatusInvalidator"/> sobre el caché en
/// memoria del API (ADR-020). Lo consumen el panel Admin (al desactivar o
/// reactivar) y la validación del JWT (que también lo rellena).
/// </summary>
public class MemoryAccountStatusInvalidator(IMemoryCache cache) : IAccountStatusInvalidator
{
    public void Invalidate(Guid userId)
        => cache.Remove(AccountStatusCache.KeyFor(userId));
}
