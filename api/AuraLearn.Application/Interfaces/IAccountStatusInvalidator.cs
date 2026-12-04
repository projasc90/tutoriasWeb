namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Invalida el estado cacheado de una cuenta (ADR-020).
///
/// Desde que la validación del JWT comprueba que la cuenta sigue activa, el
/// resultado se cachea unos segundos para no consultar la BD en cada request.
/// Al desactivar o reactivar hay que invalidar esa entrada para que el efecto
/// sea inmediato: la implementación vive en el API (caché en memoria), porque
/// <c>Application</c> no depende del sistema de caché de ASP.NET Core.
/// </summary>
public interface IAccountStatusInvalidator
{
    /// <summary>Olvida el estado cacheado del usuario indicado (idempotente).</summary>
    void Invalidate(Guid userId);
}
