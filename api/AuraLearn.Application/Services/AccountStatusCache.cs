namespace AuraLearn.Application.Services;

/// <summary>
/// Claves y TTL del caché del estado activo de las cuentas (ADR-020).
///
/// La validación del JWT consulta la BD para revocar sesiones de cuentas
/// desactivadas; cachear 30 s evita una consulta por request. Al desactivar o
/// reactivar, el servicio de administración invalida la entrada para que el
/// efecto sea inmediato en el proceso que atendió la petición (otras instancias
/// lo ven como máximo en <see cref="Ttl"/>).
/// </summary>
public static class AccountStatusCache
{
    /// <summary>Vida máxima de una entrada; también el peor retardo de propagación.</summary>
    public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);

    /// <summary>Clave por usuario. Compartida entre la validación del token y el panel Admin.</summary>
    public static string KeyFor(Guid userId) => $"account-active:{userId:N}";
}
