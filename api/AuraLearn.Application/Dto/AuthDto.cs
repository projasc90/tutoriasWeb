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
/// <param name="Phone">Teléfono de contacto opcional del usuario (8 dígitos de Costa Rica).</param>
public record AuthResponse(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    string Token,
    string? PhotoUrl = null,
    string? Phone = null);

/// <summary>
/// Perfil propio del usuario autenticado (GET/PATCH /api/auth/me).
/// Se lee de la base y no de los claims: el JWT no transporta foto ni teléfono,
/// así el perfil refleja cambios posteriores al login sin exigir uno nuevo.
/// </summary>
public record MyProfileResponse(
    Guid Id,
    string Email,
    string Role,
    string FullName,
    string? PhotoUrl,
    string? Phone);

/// <summary>
/// Campos editables del perfil propio. Los dos son opcionales con semántica PATCH:
/// <c>null</c> = no tocar. Para borrar el teléfono se envía cadena vacía.
/// </summary>
/// <param name="FullName">Nombre visible (3-200 caracteres tras recortar espacios).</param>
/// <param name="Phone">Teléfono de contacto: 8 dígitos de Costa Rica (admite guiones y prefijo +506).</param>
public record UpdateMyProfileRequest(string? FullName, string? Phone);

/// <summary>Códigos de error del perfil propio (body <c>{ error }</c> con 422).</summary>
public static class UserProfileErrors
{
    /// <summary>Nombre vacío o fuera de rango (3-200).</summary>
    public const string InvalidFullName = "PROFILE_FULL_NAME_INVALID";

    /// <summary>El teléfono no es un número nacional de 8 dígitos.</summary>
    public const string InvalidPhone = "PROFILE_PHONE_INVALID";

    /// <summary>Ningún campo cambió: el request no tiene efecto.</summary>
    public const string NothingToUpdate = "PROFILE_UPDATE_EMPTY";
}

/// <summary>Cuerpo de error de autenticación (mismo formato <c>{ error }</c> del resto del API).</summary>
public record AuthErrorResponse(string Error);

/// <summary>Códigos de error de autenticación.</summary>
public static class AuthErrors
{
    /// <summary>La cuenta fue desactivada por el Admin (403, no 401).</summary>
    public const string AccountDisabled = "ACCOUNT_DISABLED";
}
