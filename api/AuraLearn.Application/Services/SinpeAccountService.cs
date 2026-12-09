using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>Validador de la configuración SINPE que edita el Admin.</summary>
public class UpdateSinpeAccountValidator : AbstractValidator<UpdateSinpeAccountRequest>
{
    public UpdateSinpeAccountValidator()
    {
        // SINPE Móvil de Costa Rica: exactamente 8 dígitos.
        RuleFor(r => r.ReceptorPhone)
            .NotEmpty()
            .Must(BeEightDigits)
            .WithMessage("El número receptor debe tener exactamente 8 dígitos.");

        RuleFor(r => r.ReceptorName).NotEmpty().MinimumLength(3).MaximumLength(120);
        RuleFor(r => r.PaymentReason).NotEmpty().MinimumLength(3).MaximumLength(40);
    }

    private static bool BeEightDigits(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Trim().Length == 8 &&
        value.Trim().All(char.IsAsciiDigit);
}

/// <summary>
/// Caso de uso de la cuenta SINPE de plataforma: lectura pública para el
/// checkout y edición exclusiva del Admin.
///
/// <para>
/// La fuente de verdad es la fila única en BD. El número de <c>Sinpe__ReceptorPhone</c>
/// sigue validándose al arrancar (fail-fast) y se usa como seed/fallback cuando
/// la fila aún no existe, para no publicar un número de prueba.
/// </para>
/// </summary>
public class SinpeAccountService(
    ISinpeAccountRepository repository,
    SinpeConfig fallback,
    UpdateSinpeAccountValidator validator)
{
    /// <summary>Configuración vigente, con fallback a la configuración de arranque.</summary>
    public async Task<SinpeAccountDto> GetAsync(CancellationToken ct)
    {
        var account = await repository.GetAsync(ct);
        return ToDto(account);
    }

    /// <summary>Define la cuenta SINPE (upsert) con auditoría del Admin.</summary>
    public async Task<SinpeAccountResult> UpdateAsync(
        UpdateSinpeAccountRequest request, Guid adminUserId, CancellationToken ct)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
            return SinpeAccountResult.Invalid(ErrorCodeFor(validation.Errors[0].PropertyName));

        var entity = await repository.GetAsync(ct) ?? new SinpeAccount();
        entity.ReceptorPhone = request.ReceptorPhone.Trim();
        entity.ReceptorName = request.ReceptorName.Trim();
        entity.PaymentReason = request.PaymentReason.Trim();
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = adminUserId;

        await repository.UpsertAsync(entity, ct);
        return SinpeAccountResult.Ok(ToDto(entity));
    }

    private SinpeAccountDto ToDto(SinpeAccount? account) => account is null
        ? new SinpeAccountDto(
            fallback.ReceptorPhone,
            SinpeAccountDefaults.ReceptorName,
            SinpeAccountDefaults.PaymentReason,
            DateTime.MinValue)
        : new SinpeAccountDto(
            account.ReceptorPhone,
            account.ReceptorName,
            account.PaymentReason,
            account.UpdatedAt);

    private static string ErrorCodeFor(string propertyName) => propertyName switch
    {
        nameof(UpdateSinpeAccountRequest.ReceptorPhone) => SinpeAccountErrors.InvalidPhone,
        nameof(UpdateSinpeAccountRequest.ReceptorName) => SinpeAccountErrors.InvalidName,
        nameof(UpdateSinpeAccountRequest.PaymentReason) => SinpeAccountErrors.InvalidReason,
        _ => SinpeAccountErrors.Invalid,
    };
}

/// <summary>Resultado tipado de la edición de la cuenta SINPE.</summary>
public record SinpeAccountResult(bool IsInvalid, string? ErrorCode = null, SinpeAccountDto? Value = null)
{
    public static SinpeAccountResult Ok(SinpeAccountDto value) => new(false, null, value);
    public static SinpeAccountResult Invalid(string? code = null) =>
        new(true, code ?? SinpeAccountErrors.Invalid);
}
