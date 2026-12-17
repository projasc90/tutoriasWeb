using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using FluentValidation;

namespace AuraLearn.Application.Services;

/// <summary>Validador de los criterios de búsqueda de tutores del panel Admin.</summary>
public class AdminTutorSearchCriteriaValidator : AbstractValidator<AdminTutorSearchCriteria>
{
    public const int MaxPageSize = 100;

    public AdminTutorSearchCriteriaValidator()
    {
        RuleFor(c => c.Page).GreaterThanOrEqualTo(1);
        RuleFor(c => c.PageSize).GreaterThanOrEqualTo(1).LessThanOrEqualTo(MaxPageSize);
        RuleFor(c => c.Query).MaximumLength(200);
    }
}

/// <summary>Validador de la edición de un tutor desde el panel Admin.</summary>
public class AdminUpdateTutorValidator : AbstractValidator<AdminUpdateTutorRequest>
{
    public AdminUpdateTutorValidator()
    {
        RuleFor(r => r.Name).Length(3, 200).When(r => r.Name is not null);
        RuleFor(r => r.Credentials).Length(2, 200).When(r => r.Credentials is not null);
        RuleFor(r => r.Specialization).MaximumLength(100).When(r => r.Specialization is not null);
        RuleFor(r => r.Institutions)
            .Must((request, institutions) => InstitutionList.IsValid(request.Institution, institutions))
            .When(r => r.Institutions is not null || r.Institution is not null)
            .WithMessage($"Selecciona entre 1 y {InstitutionList.MaxItems} instituciones (cada una de 2 a 100 caracteres).");
        // Rango amplio pero acotado: por debajo no cubre ni una hora de trabajo,
        // por encima no es una tarifa de tutoría realista en colones.
        RuleFor(r => r.PriceCrc).InclusiveBetween(7000, 500_000).When(r => r.PriceCrc.HasValue);
        RuleFor(r => r.Bio).Length(20, 1000).When(r => r.Bio is not null);
        RuleFor(r => r.Subjects)
            .Must(s => s!.Count is >= 1 and <= 12)
            .When(r => r.Subjects is not null)
            .WithMessage("Entre 1 y 12 materias.");
        RuleForEach(r => r.Subjects)
            .NotEmpty()
            .MaximumLength(60)
            .When(r => r.Subjects is not null);
    }
}

/// <summary>Resultado tipado del listado de tutores para el panel Admin.</summary>
public record AdminTutorSearchResult(PagedResult<AdminTutorDto>? Value, bool IsInvalid = false)
{
    public static AdminTutorSearchResult Ok(PagedResult<AdminTutorDto> value) => new(value);
    public static AdminTutorSearchResult Invalid() => new(default, IsInvalid: true);
}

/// <summary>Resultado tipado de la edición de un tutor desde el panel Admin.</summary>
public record AdminUpdateTutorResult(
    AdminTutorDto? Value = null,
    bool IsNotFound = false,
    bool IsInvalid = false,
    string? ErrorCode = null)
{
    public static AdminUpdateTutorResult Ok(AdminTutorDto value) => new(Value: value);
    public static AdminUpdateTutorResult NotFound() => new(IsNotFound: true);
    public static AdminUpdateTutorResult Invalid(string errorCode) =>
        new(IsInvalid: true, ErrorCode: errorCode);
}

/// <summary>
/// Caso de uso: gestión de tutores desde el panel Admin.
///
/// El estado de la cuenta (activa/suspendida) NO se cambia aquí: es un atributo
/// del usuario y se gestiona con <c>PATCH /api/admin/users/{id}</c> para que la
/// revocación de sesión y el bloqueo de login apliquen igual a estudiantes y
/// tutores. Este servicio edita solo el perfil profesional (perfil del directorio).
/// </summary>
public class AdminTutorService(
    ITutorRepository tutors,
    AdminTutorSearchCriteriaValidator searchValidator,
    AdminUpdateTutorValidator updateValidator)
{
    public async Task<AdminTutorSearchResult> SearchAsync(
        AdminTutorSearchCriteria criteria, CancellationToken ct)
    {
        if (!searchValidator.Validate(criteria).IsValid)
            return AdminTutorSearchResult.Invalid();

        var (items, totalCount) = await tutors.SearchForAdminAsync(criteria, ct);

        var dtos = items.Select(ToDto).ToList();
        return AdminTutorSearchResult.Ok(
            new PagedResult<AdminTutorDto>(dtos, criteria.Page, criteria.PageSize, totalCount));
    }

    /// <summary>
    /// Actualiza los campos enviados (null = no tocar) del perfil del tutor.
    /// El estado de verificación no se edita aquí: tiene su propio flujo con
    /// documentos y gate de aprobación.
    /// </summary>
    public async Task<AdminUpdateTutorResult> UpdateAsync(
        Guid tutorId, AdminUpdateTutorRequest request, CancellationToken ct)
    {
        var validation = updateValidator.Validate(request);
        if (!validation.IsValid)
            return AdminUpdateTutorResult.Invalid(ErrorCodeFor(validation.Errors[0].PropertyName));

        var tutor = await tutors.GetByIdAsync(tutorId, ct);
        if (tutor is null)
            return AdminUpdateTutorResult.NotFound();

        var changed = false;

        if (request.Name is not null)
        {
            tutor.Name = request.Name.Trim();
            changed = true;
        }
        if (request.Credentials is not null)
        {
            tutor.Credentials = request.Credentials.Trim();
            changed = true;
        }
        if (request.Specialization is not null)
        {
            tutor.Specialization = Normalize(request.Specialization);
            changed = true;
        }
        if (request.Institutions is not null || request.Institution is not null)
        {
            tutor.Institutions = InstitutionList.Resolve(request.Institution, request.Institutions);
            changed = true;
        }
        if (request.PriceCrc is not null)
        {
            tutor.PriceCrc = request.PriceCrc.Value;
            // La tarifa en USD se mantiene coherente con el contrato existente
            // (~₡570 por USD) sin exponerla: el producto es mono-moneda (ADR-014).
            tutor.PriceUsd = Math.Max(1, (int)Math.Round(request.PriceCrc.Value / 570m));
            changed = true;
        }
        if (request.Bio is not null)
        {
            tutor.Bio = request.Bio.Trim();
            changed = true;
        }
        if (request.Subjects is not null)
        {
            tutor.Subjects = request.Subjects
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            changed = true;
        }
        if (request.Featured is not null)
        {
            tutor.Featured = request.Featured.Value;
            changed = true;
        }

        if (!changed)
            return AdminUpdateTutorResult.Invalid(AdminTutorErrors.NothingToUpdate);

        await tutors.UpdateAsync(tutor, ct);

        // Se devuelve la fila real (email, estado y métricas) en lugar de
        // inventar ceros: la UI repinta la fila con datos consistentes.
        var row = await tutors.GetForAdminAsync(tutor.Id, ct);
        return row is null
            ? AdminUpdateTutorResult.NotFound()
            : AdminUpdateTutorResult.Ok(ToDto(row));
    }

    private static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim();
    }

    private static AdminTutorDto ToDto(AdminTutorRow row) => new(
        row.Tutor.Id,
        row.Tutor.UserId,
        row.Tutor.Name,
        row.Email,
        row.Tutor.Credentials,
        row.Tutor.Specialization,
        row.Tutor.Institutions.FirstOrDefault() ?? "",
        row.Tutor.Subjects,
        row.Tutor.PriceCrc,
        row.Tutor.PriceUsd,
        row.Tutor.Bio,
        row.Tutor.Featured,
        row.Tutor.VerificationStatus,
        row.Tutor.Rating,
        row.Tutor.Reviews,
        row.IsActive,
        row.CompletedSessions,
        row.PendingPayoutCrc,
        row.Tutor.CreatedAt)
    {
        Institutions = row.Tutor.Institutions,
    };

    private static string ErrorCodeFor(string propertyName) => propertyName switch
    {
        nameof(AdminUpdateTutorRequest.Name) => AdminTutorErrors.InvalidName,
        nameof(AdminUpdateTutorRequest.Credentials) => AdminTutorErrors.InvalidCredentials,
        nameof(AdminUpdateTutorRequest.Specialization) => AdminTutorErrors.InvalidSpecialization,
        nameof(AdminUpdateTutorRequest.Institution) => AdminTutorErrors.InvalidInstitution,
        nameof(AdminUpdateTutorRequest.Institutions) => AdminTutorErrors.InvalidInstitution,
        nameof(AdminUpdateTutorRequest.PriceCrc) => AdminTutorErrors.InvalidPrice,
        nameof(AdminUpdateTutorRequest.Bio) => AdminTutorErrors.InvalidBio,
        nameof(AdminUpdateTutorRequest.Subjects) => AdminTutorErrors.InvalidSubjects,
        _ => AdminTutorErrors.NothingToUpdate,
    };
}
