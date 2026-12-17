using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>
/// Validador de la edición del perfil propio (nombre y teléfono opcional).
/// El nombre se recorta antes de medir; el teléfono admite las formas en que la
/// gente lo escribe («8888-1234», «+506 8888 1234») y se guarda normalizado.
/// </summary>
public class UpdateMyProfileValidator : AbstractValidator<UpdateMyProfileRequest>
{
    public const int MinNameLength = 3;
    public const int MaxNameLength = 200;

    public UpdateMyProfileValidator()
    {
        RuleFor(r => r.FullName)
            .Must(value => value is null || value.Trim().Length is >= MinNameLength and <= MaxNameLength)
            .WithMessage($"El nombre debe tener entre {MinNameLength} y {MaxNameLength} caracteres.");

        RuleFor(r => r.Phone)
            .Must(value => string.IsNullOrWhiteSpace(value) || TutorPhone.IsValid(value))
            .WithMessage("El teléfono debe tener 8 dígitos (por ejemplo 8888-1234).");
    }
}

/// <summary>Resultado tipado de la edición del perfil propio.</summary>
public record UserProfileResult(
    MyProfileResponse? Value = null,
    bool IsUpdated = false,
    bool IsInvalid = false,
    bool IsNotFound = false,
    string? ErrorCode = null)
{
    public static UserProfileResult Updated(MyProfileResponse value) => new(value, IsUpdated: true);
    public static UserProfileResult Invalid(string errorCode) => new(IsInvalid: true, ErrorCode: errorCode);
    public static UserProfileResult NotFound() => new(IsNotFound: true);
}

/// <summary>
/// Casos de uso del perfil propio del usuario autenticado: lectura de datos no
/// sensibles y edición del nombre visible y del teléfono de contacto.
///
/// <para>
/// El teléfono de este servicio es el de <b>contacto del usuario</b>, no el de
/// cobro del tutor (ese vive en <c>tutors.phone</c> y lo edita
/// <c>TutorProfileService</c>). Por eso se normaliza con <c>TutorPhone</c> reutilizando
/// la regla de 8 dígitos de Costa Rica.
/// </para>
/// </summary>
public class UserProfileService(
    IUserRepository users,
    UpdateMyProfileValidator validator)
{
    /// <summary>Perfil propio, o <c>null</c> si la cuenta ya no existe.</summary>
    public async Task<MyProfileResponse?> GetAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is null ? null : ToResponse(user);
    }

    /// <summary>
    /// Aplica los cambios recibidos y devuelve el perfil canónico tras la
    /// escritura (evita un segundo GET). Sin campos ⇒ 422: un PATCH vacío no
    /// debe escribir ni auditarse como cambio.
    /// </summary>
    public async Task<UserProfileResult> UpdateAsync(
        Guid userId, UpdateMyProfileRequest request, CancellationToken ct)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
        {
            var nameFailed = validation.Errors.Any(error =>
                error.PropertyName == nameof(UpdateMyProfileRequest.FullName));

            return UserProfileResult.Invalid(nameFailed
                ? UserProfileErrors.InvalidFullName
                : UserProfileErrors.InvalidPhone);
        }

        var fullName = request.FullName?.Trim();

        // `null` = no tocar; cadena vacía = borrar. Sin esto no se podría
        // distinguir «no envié el campo» de «quita mi teléfono».
        var phoneProvided = request.Phone is not null;
        var phone = phoneProvided ? TutorPhone.Normalize(request.Phone) : null;

        if (fullName is null && !phoneProvided)
            return UserProfileResult.Invalid(UserProfileErrors.NothingToUpdate);

        var user = await users.GetByIdAsync(userId, ct);
        if (user is null) return UserProfileResult.NotFound();

        if (fullName is not null) user.FullName = fullName;
        if (phoneProvided) user.Phone = phone;

        await users.UpdateAsync(user, ct);
        return UserProfileResult.Updated(ToResponse(user));
    }

    private static MyProfileResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.Role.ToString(), user.FullName, user.PhotoUrl, user.Phone);
}
