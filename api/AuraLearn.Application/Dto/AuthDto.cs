namespace AuraLearn.Application.Dto;

/// <summary>Solicitud de registro de usuario.</summary>
public record RegisterRequest(string Email, string Password, string FullName);

/// <summary>Solicitud de inicio de sesión.</summary>
public record LoginRequest(string Email, string Password);

/// <summary>
/// Solicitud de inicio de sesión con Google: el ID token que emite Firebase Auth
/// en el navegador. El backend lo verifica contra las llaves públicas del proyecto.
/// </summary>
public record GoogleLoginRequest(string IdToken);

/// <summary>Respuesta de autenticación (nunca expone el hash).</summary>
/// <param name="PhotoUrl">Foto de perfil del proveedor externo, si existe.</param>
public record AuthResponse(Guid Id, string Email, string FullName, string Role, string Token, string? PhotoUrl = null);

/// <summary>Cuerpo de error de autenticación (mismo formato <c>{ error }</c> del resto del API).</summary>
public record AuthErrorResponse(string Error);

/// <summary>Códigos de error de autenticación.</summary>
public static class AuthErrors
{
    /// <summary>La cuenta fue desactivada por el Admin (403, no 401).</summary>
    public const string AccountDisabled = "ACCOUNT_DISABLED";
}
