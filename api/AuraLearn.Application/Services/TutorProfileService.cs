using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>
/// Validador de la actualización del perfil del tutor autenticado.
/// Mismas reglas de negocio que la postulación (SubmitTutorApplicationValidator).
/// </summary>
public class UpdateTutorProfileValidator : AbstractValidator<UpdateTutorProfileRequest>
{
    public UpdateTutorProfileValidator()
    {
        RuleFor(r => r.Credentials).NotEmpty().MaximumLength(200);
        RuleFor(r => r.Specialization).MaximumLength(100);
        RuleFor(r => r.Institutions)
            .Must((request, institutions) => InstitutionList.IsValid(request.Institution, institutions))
            .WithMessage($"Selecciona entre 1 y {InstitutionList.MaxItems} instituciones (cada una de 2 a 100 caracteres).");
        RuleFor(r => r.Bio).NotEmpty().MaximumLength(1000);
        RuleFor(r => r.Subjects).NotEmpty().Must(s => s.Count <= 8)
            .WithMessage("Se permiten entre 1 y 8 materias");
        RuleFor(r => r.PriceCrc).InclusiveBetween(7000, 50000);
        RuleFor(r => r.PriceUsd).InclusiveBetween(1, 100);

        // Misma regla que el alta: el número se usa para girar la liquidación, así
        // que un perfil no se guarda sin él. Los tutores anteriores al campo deben
        // añadirlo la próxima vez que editen su perfil.
        RuleFor(r => r.Phone).NotEmpty()
            .WithMessage("Escribe tu número de teléfono para SINPE Móvil.")
            .Must(TutorPhone.IsValid)
            .WithMessage("El teléfono debe tener 8 dígitos (por ejemplo 8888-1234).");

        // Metodología: título y hasta 3 pasos. El detalle de cada paso se valida
        // en `ValidateApproach` porque FluentValidation no desciende a colecciones
        // de records sin reglas propias.
        RuleFor(r => r.ApproachTitle).MaximumLength(120);
        RuleFor(r => r.ApproachItems).Must(items => items is null || items.Count <= ApproachItemsCodec.MaxItems)
            .WithMessage($"Se permiten hasta {ApproachItemsCodec.MaxItems} pasos de metodología");
    }
}

/// <summary>
/// Casos de uso del perfil del tutor autenticado: consulta y edición de
/// título, especialización, universidad, bio, materias y tarifas.
/// No expone Rating/Reviews/Featured (solo el sistema los muta) ni el estado
/// de verificación (solo el admin, vía TutorApplicationService.DecideAsync).
/// </summary>
public class TutorProfileService(
    ITutorRepository tutors,
    UpdateTutorProfileValidator validator)
{
    public async Task<TutorProfileResult<TutorProfileResponse>> GetProfileForCurrentUserAsync(
        Guid userId, CancellationToken ct)
    {
        var tutor = await tutors.GetByUserIdAsync(userId, ct);
        if (tutor is null)
            return TutorProfileResult<TutorProfileResponse>.NotFound();

        return TutorProfileResult<TutorProfileResponse>.Found(ToResponse(tutor));
    }

    public async Task<TutorProfileResult<TutorProfileResponse>> UpdateProfileForCurrentUserAsync(
        Guid userId, UpdateTutorProfileRequest request, CancellationToken ct)
    {
        if (!validator.Validate(request).IsValid)
            return TutorProfileResult<TutorProfileResponse>.Invalid();

        // Cada paso se valida aparte: el título no puede contener el separador de
        // la columna `text[]` (lo partiría en dos al leerlo).
        if (!ValidateApproach(request.ApproachItems))
            return TutorProfileResult<TutorProfileResponse>.Invalid();

        var tutor = await tutors.GetByUserIdAsync(userId, ct);
        if (tutor is null)
            return TutorProfileResult<TutorProfileResponse>.NotFound();

        // Un tutor rechazado no edita el perfil: la re-postulación (/postular)
        // actualiza todos los campos y devuelve la fila a PendingReview.
        if (tutor.VerificationStatus == VerificationStatus.Rejected)
            return TutorProfileResult<TutorProfileResponse>.Conflict(TutorProfileErrors.ProfileRejected);

        tutor.Credentials = request.Credentials;
        tutor.Specialization = request.Specialization;
        tutor.Institutions = InstitutionList.Resolve(request.Institution, request.Institutions);
        tutor.Bio = request.Bio;
        tutor.Subjects = [.. request.Subjects.Select(SubjectNormalizer.Normalize)];
        tutor.PriceCrc = request.PriceCrc;
        tutor.PriceUsd = request.PriceUsd;
        tutor.Phone = TutorPhone.Normalize(request.Phone);
        tutor.ApproachTitle = string.IsNullOrWhiteSpace(request.ApproachTitle)
            ? null
            : request.ApproachTitle.Trim();
        tutor.ApproachItems = ApproachItemsCodec.Encode(request.ApproachItems);
        tutor.ApproachHidden = request.ApproachHidden;
        tutor.ReviewsHidden = request.ReviewsHidden;

        await tutors.UpdateAsync(tutor, ct);
        return TutorProfileResult<TutorProfileResponse>.Updated(ToResponse(tutor));
    }

    /// <summary>
    /// Reglas de cada paso de metodología: título presente (≤60) sin el separador
    /// del storage y descripción ≤240. Los pasos sin título se descartan al
    /// guardar, así que un formulario a medio llenar no bloquea el resto.
    /// </summary>
    private static bool ValidateApproach(IReadOnlyList<TutorApproachItemDto>? items)
    {
        if (items is null) return true;
        if (items.Count > ApproachItemsCodec.MaxItems) return false;

        return items.All(item =>
            string.IsNullOrWhiteSpace(item.Title) ||
            (item.Title.Trim().Length <= ApproachItemsCodec.MaxTitleLength &&
             !item.Title.Contains(ApproachItemsCodec.Separator) &&
             (item.Description?.Trim().Length ?? 0) <= ApproachItemsCodec.MaxDescriptionLength));
    }

    private static TutorProfileResponse ToResponse(Tutor t) =>
        new(t.Id, t.Name, t.Credentials, t.Specialization, t.Institutions.FirstOrDefault() ?? "", t.Bio,
            t.Subjects, t.PriceCrc, t.PriceUsd, t.VerificationStatus.ToString(), t.RejectionReason,
            TutorPhotoService.PhotoUrlOrNull(t))
        {
            ApproachTitle = t.ApproachTitle,
            ApproachItems = ApproachItemsCodec.Decode(t.ApproachItems),
            ApproachHidden = t.ApproachHidden,
            ReviewsHidden = t.ReviewsHidden,
            Phone = t.Phone,
            Institutions = t.Institutions,
        };
}
