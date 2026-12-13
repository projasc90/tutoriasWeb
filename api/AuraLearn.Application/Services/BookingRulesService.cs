using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>Validador de la edición de reglas de reserva por el Admin.</summary>
public class UpdateBookingRulesValidator : AbstractValidator<UpdateBookingRulesRequest>
{
    public UpdateBookingRulesValidator()
    {
        // Anticipación: 0 h (siempre acredita) a 7 días
        RuleFor(r => r.CancellationNoticeHours)
            .InclusiveBetween(0, 168).When(r => r.CancellationNoticeHours.HasValue);
        // Ventana de pago SINPE: 15 min a 4 h
        RuleFor(r => r.PaymentWindowMinutes)
            .InclusiveBetween(15, 240).When(r => r.PaymentWindowMinutes.HasValue);
        // Duración de slots: 15 min a 3 h
        RuleFor(r => r.SlotDurationMinutes)
            .InclusiveBetween(15, 180).When(r => r.SlotDurationMinutes.HasValue);
        // Horizonte de reserva: 1 día a 8 semanas
        RuleFor(r => r.BookingHorizonDays)
            .InclusiveBetween(1, 56).When(r => r.BookingHorizonDays.HasValue);
        // Comisión de la plataforma: 0 % (sin comisión) a 50 %
        RuleFor(r => r.PlatformCommissionPercent)
            .InclusiveBetween(0, 50).When(r => r.PlatformCommissionPercent.HasValue);
        // Comisión fija de servicio: 0 a ₡100 000 (corta errores de tipeo)
        RuleFor(r => r.PlatformFeeCrc)
            .InclusiveBetween(0, BookingRulesDefaults.MaxPlatformFeeCrc)
            .When(r => r.PlatformFeeCrc.HasValue);
        // La descripción es el texto que verá el estudiante: si hay monto, no puede ir vacía
        RuleFor(r => r.PlatformFeeDescription)
            .MaximumLength(BookingRulesDefaults.MaxPlatformFeeDescriptionLength)
            .When(r => !string.IsNullOrWhiteSpace(r.PlatformFeeDescription));
        RuleFor(r => r.PlatformFeeDescription)
            .Must(description => !string.IsNullOrWhiteSpace(description))
            .When(r => r.PlatformFeeCrc is > 0)
            .WithMessage("La descripción del cargo es obligatoria cuando se define un monto.");
    }
}

/// <summary>
/// Caso de uso: lectura y edición de las reglas de reserva de la plataforma
/// (fila única). El Admin las define; los servicios del dominio usan el valor
/// definido o el default (<see cref="BookingRulesDefaults"/>) si quedó sin definir.
/// </summary>
public class BookingRulesService(
    IBookingRulesRepository repository,
    UpdateBookingRulesValidator validator)
{
    /// <summary>Reglas vigentes (todo null si el Admin no definió ninguna aún).</summary>
    public async Task<BookingRulesDto> GetAsync(CancellationToken ct)
    {
        var rules = await repository.GetAsync(ct);
        return ToDto(rules);
    }

    /// <summary>
    /// Define las reglas (upsert de la fila única) con auditoría del Admin.
    /// Reglas vacías (null) quedan sin definir → default en los consumidores.
    /// </summary>
    public async Task<BookingRulesResult> UpdateAsync(
        UpdateBookingRulesRequest request, Guid adminUserId, CancellationToken ct)
    {
        var validation = validator.Validate(request);
        if (!validation.IsValid)
            return BookingRulesResult.Invalid(ErrorCodeFor(validation.Errors[0].PropertyName));

        var entity = await repository.GetAsync(ct) ?? new BookingRules();
        entity.CancellationNoticeHours = request.CancellationNoticeHours;
        entity.PaymentWindowMinutes = request.PaymentWindowMinutes;
        entity.SlotDurationMinutes = request.SlotDurationMinutes;
        entity.BookingHorizonDays = request.BookingHorizonDays;
        entity.PlatformCommissionPercent = request.PlatformCommissionPercent;

        // Sin monto (null o 0) no hay cargo: se limpian ambos campos para que el
        // checkout no muestre una fila con ₡0 y la respuesta diga «sin definir».
        var fee = request.PlatformFeeCrc is > 0 ? request.PlatformFeeCrc : null;
        entity.PlatformFeeCrc = fee;
        entity.PlatformFeeDescription = fee is null
            ? null
            : request.PlatformFeeDescription?.Trim();

        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = adminUserId;

        await repository.UpsertAsync(entity, ct);
        return BookingRulesResult.Ok(ToDto(entity));
    }

    private static BookingRulesDto ToDto(BookingRules? rules) => rules is null
        ? new BookingRulesDto(null, null, null, null, DateTime.MinValue)
        : new BookingRulesDto(
            rules.CancellationNoticeHours,
            rules.PaymentWindowMinutes,
            rules.SlotDurationMinutes,
            rules.BookingHorizonDays,
            rules.UpdatedAt)
        {
            PlatformCommissionPercent = rules.PlatformCommissionPercent,
            PlatformFeeCrc = rules.PlatformFeeCrc,
            PlatformFeeDescription = rules.PlatformFeeDescription,
        };

    private static string ErrorCodeFor(string propertyName) => propertyName switch
    {
        nameof(UpdateBookingRulesRequest.CancellationNoticeHours) => BookingRulesErrors.InvalidCancellationNotice,
        nameof(UpdateBookingRulesRequest.PaymentWindowMinutes) => BookingRulesErrors.InvalidPaymentWindow,
        nameof(UpdateBookingRulesRequest.SlotDurationMinutes) => BookingRulesErrors.InvalidSlotDuration,
        nameof(UpdateBookingRulesRequest.BookingHorizonDays) => BookingRulesErrors.InvalidHorizon,
        nameof(UpdateBookingRulesRequest.PlatformCommissionPercent) => BookingRulesErrors.InvalidCommission,
        nameof(UpdateBookingRulesRequest.PlatformFeeCrc) => BookingRulesErrors.InvalidFee,
        nameof(UpdateBookingRulesRequest.PlatformFeeDescription) => BookingRulesErrors.InvalidFeeDescription,
        _ => BookingRulesErrors.Invalid,
    };
}

/// <summary>Resultado tipado de la edición de reglas de reserva.</summary>
public record BookingRulesResult(bool IsInvalid, string? ErrorCode = null, BookingRulesDto? Value = null)
{
    public static BookingRulesResult Ok(BookingRulesDto value) => new(false, null, value);
    public static BookingRulesResult Invalid(string? code = null) => new(true, code ?? BookingRulesErrors.Invalid);
}
