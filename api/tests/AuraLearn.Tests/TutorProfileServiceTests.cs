using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests TDD del perfil editable del tutor (GET/PUT /api/tutors/me/profile).
/// Escritos junto a la implementación de TutorProfileService (dominio de
/// verificación de tutores: TDD obligatorio).
/// </summary>
public class TutorProfileServiceTests
{
    private readonly ITutorRepository _tutors = Substitute.For<ITutorRepository>();
    private readonly UpdateTutorProfileValidator _validator = new();

    private TutorProfileService CreateService() =>
        new(_tutors, _validator);

    private static Tutor CreateTutor(VerificationStatus status = VerificationStatus.Verified) => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Name = "Dra. Ana Mora",
        Credentials = "PhD Matemáticas",
        Specialization = "Matemática Aplicada",
        Institutions = ["UCR"],
        Rating = 4.9m,
        Reviews = 12,
        Subjects = ["Cálculo I", "Álgebra Lineal"],
        PriceCrc = 14000,
        PriceUsd = 27,
        Bio = "10 años de experiencia en tutoría universitaria.",
        Featured = false,
        VerificationStatus = status,
        CreatedAt = DateTime.UtcNow,
    };

    private static UpdateTutorProfileRequest CreateValidRequest() => new(
        Credentials: "PhD Matemáticas",
        Specialization: "Estadística Aplicada",
        Institution: "UCR",
        Bio: "10 años de experiencia en tutoría universitaria.",
        Subjects: ["Cálculo I", "Estadística"],
        PriceCrc: 15000,
        PriceUsd: 29)
    {
        Phone = "88881234",
    };

    // ── GetProfileForCurrentUserAsync ──────────────────────────────

    [Fact]
    public async Task GetProfile_WithTutorRow_ReturnsMappedProfile()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var result = await service.GetProfileForCurrentUserAsync(tutor.UserId!.Value, CancellationToken.None);

        Assert.True(result.IsFound);
        var profile = result.Value!;
        Assert.Equal(tutor.Id, profile.Id);
        Assert.Equal("Dra. Ana Mora", profile.Name);
        Assert.Equal("PhD Matemáticas", profile.Credentials);
        Assert.Equal("Matemática Aplicada", profile.Specialization);
        Assert.Equal("UCR", profile.Institution);
        Assert.Equal(["UCR"], profile.Institutions);
        Assert.Equal(2, profile.Subjects.Count);
        Assert.Equal(nameof(VerificationStatus.Verified), profile.VerificationStatus);
    }

    [Fact]
    public async Task GetProfile_WithoutTutorRow_ReturnsNotFound()
    {
        _tutors.GetByUserIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Tutor?)null);

        var service = CreateService();
        var result = await service.GetProfileForCurrentUserAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }

    // ── UpdateProfileForCurrentUserAsync ───────────────────────────

    [Fact]
    public async Task UpdateProfile_WithValidRequest_UpdatesEditableFieldsOnly()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, CreateValidRequest(), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("Estadística Aplicada", tutor.Specialization);
        Assert.Equal("PhD Matemáticas", tutor.Credentials);
        Assert.Equal(["UCR"], tutor.Institutions);
        Assert.Equal(15000, tutor.PriceCrc);
        Assert.Equal(29, tutor.PriceUsd);
        // Materias normalizadas: primera letra mayúscula, conectores en minúscula.
        Assert.Equal(["Cálculo I", "Estadística"], tutor.Subjects);
        // Campos no editables por el tutor quedan intactos.
        Assert.Equal(4.9m, tutor.Rating);
        Assert.Equal(12, tutor.Reviews);
        Assert.False(tutor.Featured);
        Assert.Equal(VerificationStatus.Verified, tutor.VerificationStatus);
        await _tutors.Received(1).UpdateAsync(tutor, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_WithInstitutionsList_GuardaVariasInstituciones()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var request = CreateValidRequest() with { Institution = null, Institutions = ["UCR", "TEC"] };
        var service = CreateService();
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal(["UCR", "TEC"], tutor.Institutions);
        Assert.Equal("UCR", result.Value!.Institution);
        Assert.Equal(["UCR", "TEC"], result.Value.Institutions);
    }

    [Fact]
    public async Task UpdateProfile_NormalizesSubjectCasing()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with { Subjects = ["cálculo i", "estadística y probabilidad", "TOEFL"] };
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal(["Cálculo I", "Estadística y Probabilidad", "TOEFL"], tutor.Subjects);
    }

    [Fact]
    public async Task UpdateProfile_normaliza_y_guarda_el_telefono()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with { Phone = "8888 4321" };
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("88884321", tutor.Phone);
        Assert.Equal("88884321", result.Value!.Phone);
    }

    [Fact]
    public async Task UpdateProfile_sin_telefono_es_invalido()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with { Phone = null };
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsInvalid);
        await _tutors.DidNotReceive().UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_con_telefono_invalido_es_invalido()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with { Phone = "123" };
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsInvalid);
        await _tutors.DidNotReceive().UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_WithInvalidRequest_ReturnsInvalid()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var invalid = CreateValidRequest() with { PriceCrc = 0 };
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, invalid, CancellationToken.None);

        Assert.True(result.IsInvalid);
        await _tutors.DidNotReceive().UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_WithoutTutorRow_ReturnsNotFound()
    {
        _tutors.GetByUserIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Tutor?)null);

        var service = CreateService();
        var result = await service.UpdateProfileForCurrentUserAsync(
            Guid.NewGuid(), CreateValidRequest(), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task UpdateProfile_WhenRejected_ReturnsConflictWithReapplyCode()
    {
        var tutor = CreateTutor(VerificationStatus.Rejected);
        tutor.RejectionReason = "Título no verificable";
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, CreateValidRequest(), CancellationToken.None);

        Assert.True(result.IsConflict);
        Assert.Equal(TutorProfileErrors.ProfileRejected, result.ErrorCode);
        await _tutors.DidNotReceive().UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_WhenPendingReview_AllowsEditing()
    {
        // Un postulante pendiente puede corregir su alta mientras espera revisión.
        var tutor = CreateTutor(VerificationStatus.PendingReview);
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, CreateValidRequest(), CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal(VerificationStatus.PendingReview, tutor.VerificationStatus);
        await _tutors.Received(1).UpdateAsync(tutor, Arg.Any<CancellationToken>());
    }

    // ── Metodología y visibilidad de reseñas ──────────────────────

    [Fact]
    public async Task UpdateProfile_WithApproach_PersistsTitleItemsAndToggles()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with
        {
            ApproachTitle = "  Mi método  ",
            ApproachItems =
            [
                new TutorApproachItemDto("Diagnóstico", "Ubico los vacíos antes de empezar."),
                new TutorApproachItemDto("Práctica guiada", "Resolvemos juntos paso a paso."),
            ],
            ApproachHidden = false,
            ReviewsHidden = true,
        };

        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsUpdated);
        Assert.Equal("Mi método", tutor.ApproachTitle);
        Assert.Equal(2, tutor.ApproachItems.Count);
        Assert.Equal("Diagnóstico|Ubico los vacíos antes de empezar.", tutor.ApproachItems[0]);
        Assert.True(tutor.ReviewsHidden);
        Assert.False(tutor.ApproachHidden);

        // El response devuelve el contrato tipado, no la fila cruda.
        Assert.Equal(2, result.Value!.ApproachItems.Count);
        Assert.Equal("Diagnóstico", result.Value!.ApproachItems[0].Title);
        Assert.True(result.Value!.ReviewsHidden);
    }

    [Fact]
    public async Task UpdateProfile_WithBlankApproachTitle_StoresNull()
    {
        var tutor = CreateTutor();
        tutor.ApproachTitle = "Viejo título";
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with { ApproachTitle = "   " };
        await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.Null(tutor.ApproachTitle);
    }

    [Fact]
    public async Task UpdateProfile_WithMoreThanThreeApproachItems_ReturnsInvalid()
    {
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with
        {
            ApproachItems =
            [
                new TutorApproachItemDto("Uno", ""),
                new TutorApproachItemDto("Dos", ""),
                new TutorApproachItemDto("Tres", ""),
                new TutorApproachItemDto("Cuatro", ""),
            ],
        };

        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsInvalid);
        await _tutors.DidNotReceive().UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateProfile_WithSeparatorInApproachTitle_ReturnsInvalid()
    {
        // El carácter «|» es el separador de la columna text[]: un título que lo
        // contenga se partiría en dos al leerlo.
        var tutor = CreateTutor();
        _tutors.GetByUserIdAsync(tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(tutor);

        var service = CreateService();
        var request = CreateValidRequest() with
        {
            ApproachItems = [new TutorApproachItemDto("A|B", "Descripción")],
        };

        var result = await service.UpdateProfileForCurrentUserAsync(
            tutor.UserId!.Value, request, CancellationToken.None);

        Assert.True(result.IsInvalid);
    }
}
