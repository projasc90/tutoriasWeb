using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace AuraLearn.Application.Services;

/// <summary>Validador de registro: email formato, password ≥8, nombre requerido.</summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
        RuleFor(r => r.Password).NotEmpty().MinimumLength(8);
        RuleFor(r => r.FullName).NotEmpty().MaximumLength(200);
    }
}

/// <summary>Validador del login con Google: el ID token es obligatorio.</summary>
public class GoogleLoginRequestValidator : AbstractValidator<GoogleLoginRequest>
{
    public GoogleLoginRequestValidator()
    {
        RuleFor(r => r.IdToken).NotEmpty();
    }
}

/// <summary>Resultado tipado de las operaciones de auth.</summary>
public record AuthResult<T>(
    T? Value,
    bool IsConflict = false,
    bool IsUnauthorized = false,
    bool IsInvalid = false,
    bool IsDisabled = false)
{
    public static AuthResult<T> Ok(T value) => new(value);
    public static AuthResult<T> Conflict() => new(default, IsConflict: true);
    public static AuthResult<T> Unauthorized() => new(default, IsUnauthorized: true);
    public static AuthResult<T> Invalid() => new(default, IsInvalid: true);

    /// <summary>
    /// La identidad es correcta pero la cuenta está desactivada por el Admin.
    /// Se distingue de <see cref="Unauthorized"/> para no confundir al usuario
    /// con «contraseña incorrecta» y para no revelar el estado en el login local.
    /// </summary>
    public static AuthResult<T> Disabled() => new(default, IsDisabled: true);
}

/// <summary>
/// Casos de uso de autenticación: registro, login y emisión de JWT.
/// Dominio crítico (auth/seguridad): TDD obligatorio, tests en AuthServiceTests.
/// </summary>
public class AuthService(
    IUserRepository users,
    IJwtTokenService tokens,
    IPasswordHasher<User> hasher,
    RegisterRequestValidator validator,
    IExternalIdentityVerifier externalIdentities,
    GoogleLoginRequestValidator googleValidator)
{
    /// <summary>Proveedor externo soportado (único: Google mediante Firebase Auth).</summary>
    public const string GoogleProvider = "google";

    public async Task<AuthResult<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        if (!validator.Validate(request).IsValid)
            return AuthResult<AuthResponse>.Invalid();

        var existing = await users.GetByEmailAsync(request.Email, ct);
        if (existing is not null)
            return AuthResult<AuthResponse>.Conflict();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            FullName = request.FullName,
            Role = Domain.Enums.Role.Estudiante,
            CreatedAt = DateTime.UtcNow,
            PasswordHash = string.Empty, // se asigna inmediatamente abajo con el hasher
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        await users.AddAsync(user, ct);

        return AuthResult<AuthResponse>.Ok(ToResponse(user));
    }

    public async Task<AuthResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email, ct);
        if (user is null)
            return AuthResult<AuthResponse>.Unauthorized();

        // Cuenta creada solo con Google: no hay hash local que verificar. Se
        // responde igual que una contraseña incorrecta para no revelar qué
        // cuentas son de Google (enumeración de usuarios).
        if (string.IsNullOrEmpty(user.PasswordHash))
            return AuthResult<AuthResponse>.Unauthorized();

        var verification = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return AuthResult<AuthResponse>.Unauthorized();

        // La verificación de credenciales va antes que el estado de la cuenta:
        // así una contraseña incorrecta nunca revela que la cuenta está suspendida.
        if (!user.IsActive)
            return AuthResult<AuthResponse>.Disabled();

        return AuthResult<AuthResponse>.Ok(ToResponse(user));
    }

    /// <summary>
    /// Inicia sesión con el ID token de Google (Firebase Auth). Verifica el token
    /// contra el emisor, resuelve o crea la cuenta local y emite el JWT propio.
    /// Prioridad de resolución: subject externo → email (vincula la cuenta
    /// existente conservando rol y contraseña) → alta automática como Estudiante.
    /// </summary>
    public async Task<AuthResult<AuthResponse>> LoginWithGoogleAsync(GoogleLoginRequest request, CancellationToken ct)
    {
        if (!googleValidator.Validate(request).IsValid)
            return AuthResult<AuthResponse>.Invalid();

        var identity = await externalIdentities.VerifyAsync(request.IdToken, ct);
        if (identity is null)
            return AuthResult<AuthResponse>.Unauthorized();

        var user = await users.GetByExternalIdentityAsync(GoogleProvider, identity.Subject, ct);

        // Cuenta suspendida por el Admin: se rechaza antes de cualquier escritura
        // para no re-vincular la identidad de Google a una cuenta desactivada.
        if (user is not null && !user.IsActive)
            return AuthResult<AuthResponse>.Disabled();

        if (user is null)
        {
            // Sin vínculo por subject: si el email ya existe, es la misma persona
            // que se registró con contraseña. Se vincula en lugar de duplicar la
            // cuenta (conserva rol, historial, reservas y contraseña).
            user = await users.GetByEmailAsync(identity.Email, ct);

            if (user is not null && !user.IsActive)
                return AuthResult<AuthResponse>.Disabled();

            if (user is not null)
            {
                user.ExternalProvider = GoogleProvider;
                user.ExternalSubject = identity.Subject;
                user.PhotoUrl = NormalizePhotoUrl(identity.PhotoUrl) ?? user.PhotoUrl;
                await users.UpdateAsync(user, ct);
            }
        }
        else if (ShouldRefreshPhoto(user, identity.PhotoUrl))
        {
            // La cuenta ya estaba vinculada: Google puede haber cambiado la foto
            // (o el usuario no tenía ninguna). Solo se escribe si hay diferencia.
            user.PhotoUrl = NormalizePhotoUrl(identity.PhotoUrl);
            await users.UpdateAsync(user, ct);
        }

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                Email = identity.Email,
                FullName = identity.FullName,
                Role = Domain.Enums.Role.Estudiante,
                ExternalProvider = GoogleProvider,
                ExternalSubject = identity.Subject,
                PhotoUrl = NormalizePhotoUrl(identity.PhotoUrl),
                CreatedAt = DateTime.UtcNow,
                PasswordHash = null, // sin contraseña local: la identidad vive en Google
            };
            await users.AddAsync(user, ct);
        }

        return AuthResult<AuthResponse>.Ok(ToResponse(user));
    }

    /// <summary>Normaliza la foto del proveedor: vacío o espacios → sin foto.</summary>
    private static string? NormalizePhotoUrl(string? photoUrl) =>
        string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim();

    /// <summary>
    /// Decide si hay que reescribir la foto de una cuenta ya vinculada. Un token
    /// sin claim <c>picture</c> no debe borrar la foto que ya se tenía.
    /// </summary>
    private static bool ShouldRefreshPhoto(User user, string? photoUrl)
    {
        var normalized = NormalizePhotoUrl(photoUrl);
        return normalized is not null && !string.Equals(normalized, user.PhotoUrl, StringComparison.Ordinal);
    }

    private AuthResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.FullName, user.Role.ToString(), tokens.GenerateToken(user), user.PhotoUrl, user.Phone);
}
