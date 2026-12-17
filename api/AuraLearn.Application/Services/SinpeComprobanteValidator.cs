using AuraLearn.Application.Dto;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>
/// Valida un comprobante SINPE contra la reserva antes de agregarlo a la cola del Admin.
/// Reglas: monto exacto, receptor coincide, ventana temporal válida, formato de nº confirmación.
/// La firma digital real se sustituye por confirmación manual del Admin (ADR-004).
/// </summary>
public class SinpeComprobanteValidator : AbstractValidator<SinpeComprobanteDto>
{
    public SinpeComprobanteValidator()
    {
        RuleFor(x => x.AmountCrc)
            .Equal(x => x.PriceCrc)
            .WithMessage("El monto del comprobante no coincide con el precio de la reserva.");

        // El número de referencia es opcional: el archivo de evidencia es la prueba
        // del pago. Si viene, se exige el formato mínimo/máximo de la columna.
        RuleFor(x => x.ConfirmationNumber)
            .Must(v => string.IsNullOrWhiteSpace(v) || (v.Trim().Length is >= 3 and <= 100))
            .WithMessage("El número de confirmación debe tener entre 3 y 100 caracteres.");

        RuleFor(x => x.ReceptorPhone)
            .Equal(x => x.ReservationPhone)
            .WithMessage("El número de teléfono receptor no coincide con el de la reserva.");

        RuleFor(x => x.ComprobanteSubmittedAt)
            .Must((dto, v) =>
                v == null ||
                (v >= dto.WindowStart && v <= dto.WindowEnd))
            .WithMessage("El comprobante fue generado fuera de la ventana de vigencia de la reserva.");
    }
}
