namespace AuraLearn.Application.Interfaces;

/// <summary>
/// Identidad externa ya verificada criptográficamente (firma, emisor, audiencia
/// y expiración). Solo se construye tras validar el ID token, nunca a partir de
/// datos que envíe el cliente sin verificar.
/// </summary>
/// <param name="Subject">Claim <c>sub</c>: identificador estable en el proveedor.</param>
/// <param name="Email">Email verificado por el proveedor.</param>
/// <param name="FullName">Nombre para mostrar (claim <c>name</c>).</param>
/// <param name="PhotoUrl">
/// URL de la foto de perfil (claim <c>picture</c>), ya saneada por el verificador.
/// Null si el proveedor no la publica.
/// </param>
public record ExternalIdentity(string Subject, string Email, string FullName, string? PhotoUrl = null);

/// <summary>
/// Puerto de verificación de ID tokens de proveedores externos (Google vía
/// Firebase Auth). Implementado por Infrastructure con las llaves públicas del
/// emisor; el Application no conoce OIDC ni Firebase.
/// </summary>
public interface IExternalIdentityVerifier
{
    /// <summary>
    /// Valida el ID token y devuelve la identidad, o <c>null</c> si el token es
    /// inválido, está expirado o fue emitido para otra audiencia/proyecto.
    /// </summary>
    Task<ExternalIdentity?> VerifyAsync(string idToken, CancellationToken ct);
}
