using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests de la regla temporal de elegibilidad de reseñas.
/// Regla: <c>Completed</c> O <c>Confirmed</c> con <c>Slot.EndAt + 1 h</c> cumplido.
/// </summary>
public class ReviewEligibilityTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Completed_es_elegible_aunque_la_sesion_no_haya_terminado()
    {
        // El tutor puede cerrar antes de la hora de fin; se confía en su decisión.
        Assert.True(ReviewService.CanReview(
            ReservationStatus.Completed, Now.AddHours(1), Now));
    }

    [Fact]
    public void Confirmed_sin_la_hora_de_gracia_tras_EndAt_no_es_elegible()
    {
        Assert.False(ReviewService.CanReview(
            ReservationStatus.Confirmed, Now.AddMinutes(-59), Now));
    }

    [Fact]
    public void Confirmed_exactamente_una_hora_tras_EndAt_es_elegible()
    {
        Assert.True(ReviewService.CanReview(
            ReservationStatus.Confirmed, Now.AddHours(-1), Now));
    }

    [Fact]
    public void Confirmed_mas_de_una_hora_tras_EndAt_es_elegible()
    {
        Assert.True(ReviewService.CanReview(
            ReservationStatus.Confirmed, Now.AddDays(-3), Now));
    }

    [Theory]
    [InlineData(ReservationStatus.PendingPayment)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData(ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Cancelled)]
    public void Estados_sin_sesion_impartida_nunca_son_elegibles(ReservationStatus status)
    {
        Assert.False(ReviewService.CanReview(status, Now.AddDays(-30), Now));
    }
}

/// <summary>
/// Tests del caso de uso de reseñas: creación, unicidad, ventana de edición,
/// propiedad de la reserva y recálculo del rating denormalizado del tutor.
/// </summary>
public class ReviewServiceTests
{
    private readonly IReviewRepository _reviews = Substitute.For<IReviewRepository>();
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly ITutorRepository _tutors = Substitute.For<ITutorRepository>();
    private readonly ReviewService _service;

    public ReviewServiceTests()
    {
        _service = new ReviewService(_reviews, _reservations, _tutors);
    }

    private static Tutor CreateTutor() => new()
    {
        Id = Guid.NewGuid(),
        Name = "M.Sc. Tutor Test",
        Credentials = "M.Sc.",
        Institutions = ["UCR"],
        Bio = "Mock",
        Subjects = ["Cálculo I"],
        PriceCrc = 14500,
        PriceUsd = 28,
        VerificationStatus = VerificationStatus.Verified,
        CreatedAt = DateTime.UtcNow,
    };

    private static Reservation CreateReservation(
        Guid studentId, Guid tutorId, ReservationStatus status, DateTime? endAt = null)
    {
        var tutor = CreateTutor();
        tutor.Id = tutorId;

        var end = endAt ?? DateTime.UtcNow.AddHours(-2);
        return new Reservation
        {
            Id = Guid.NewGuid(),
            SlotId = Guid.NewGuid(),
            StudentId = studentId,
            Status = status,
            PriceCrc = 14500,
            IdempotencyKey = Guid.NewGuid().ToString(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-30),
            CreatedAt = DateTime.UtcNow.AddHours(-3),
            Slot = new Slot
            {
                Id = Guid.NewGuid(),
                TutorId = tutorId,
                StartAt = end.AddHours(-1),
                EndAt = end,
                Tutor = tutor,
            },
        };
    }

    private static User CreateStudent(string fullName) => new()
    {
        Id = Guid.NewGuid(),
        Email = "estudiante@test.cr",
        FullName = fullName,
        Role = Role.Estudiante,
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task Create_reserva_Completed_guarda_resena_y_recalcula_rating()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var reservation = CreateReservation(studentId, tutor.Id, ReservationStatus.Completed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _reviews.GetByReservationAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns((Review?)null);
        _tutors.GetByIdAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns(tutor);
        _reviews.GetStatsAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns((4.5m, 2));

        var result = await _service.CreateAsync(
            studentId, new CreateReviewRequest(reservation.Id, 5, "Excelente sesión"), CancellationToken.None);

        Assert.True(result.IsCreated);
        Assert.Equal(5, result.Value!.Stars);
        Assert.Equal("Excelente sesión", result.Value.Comment);

        await _reviews.Received(1).AddAsync(
            Arg.Is<Review>(r => r.ReservationId == reservation.Id && r.TutorId == tutor.Id && r.Stars == 5),
            Arg.Any<CancellationToken>());

        // El rating del tutor se recalcula desde las reseñas reales
        await _tutors.Received(1).UpdateAsync(
            Arg.Is<Tutor>(t => t.Id == tutor.Id && t.Rating == 4.5m && t.Reviews == 2),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_reserva_no_elegible_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var reservation = CreateReservation(
            studentId, tutor.Id, ReservationStatus.Confirmed, DateTime.UtcNow.AddMinutes(-10));

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.CreateAsync(
            studentId, new CreateReviewRequest(reservation.Id, 5, null), CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(ReviewErrors.NotEligible, result.ErrorMessage);
        await _reviews.DidNotReceive().AddAsync(Arg.Any<Review>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_reserva_Confirmed_con_una_hora_cumplida_es_elegible()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var reservation = CreateReservation(
            studentId, tutor.Id, ReservationStatus.Confirmed, DateTime.UtcNow.AddHours(-2));

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _tutors.GetByIdAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns(tutor);
        _reviews.GetStatsAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns((5m, 1));

        var result = await _service.CreateAsync(
            studentId, new CreateReviewRequest(reservation.Id, 5, null), CancellationToken.None);

        Assert.True(result.IsCreated);
    }

    [Fact]
    public async Task Create_segunda_resena_de_la_misma_reserva_devuelve_Conflict()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var reservation = CreateReservation(studentId, tutor.Id, ReservationStatus.Completed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _reviews.GetByReservationAsync(reservation.Id, Arg.Any<CancellationToken>())
            .Returns(new Review { Id = Guid.NewGuid(), ReservationId = reservation.Id, Stars = 4 });

        var result = await _service.CreateAsync(
            studentId, new CreateReviewRequest(reservation.Id, 5, null), CancellationToken.None);

        Assert.True(result.IsConflict);
        Assert.Equal(ReviewErrors.AlreadyExists, result.ErrorMessage);
    }

    [Fact]
    public async Task Create_reserva_de_otro_estudiante_devuelve_Forbidden()
    {
        var tutor = CreateTutor();
        var reservation = CreateReservation(Guid.NewGuid(), tutor.Id, ReservationStatus.Completed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReviewRequest(reservation.Id, 5, null), CancellationToken.None);

        Assert.True(result.IsForbidden);
    }

    [Fact]
    public async Task Create_reserva_inexistente_devuelve_NotFound()
    {
        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReviewRequest(Guid.NewGuid(), 5, null), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Create_con_estrellas_fuera_de_rango_devuelve_Invalid(int stars)
    {
        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReviewRequest(Guid.NewGuid(), stars, null), CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(ReviewErrors.ValidationFailed, result.ErrorMessage);
    }

    [Fact]
    public async Task Create_con_comentario_demasiado_corto_devuelve_Invalid()
    {
        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReviewRequest(Guid.NewGuid(), 5, "bien"), CancellationToken.None);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Create_con_comentario_en_blanco_lo_normaliza_a_null()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var reservation = CreateReservation(studentId, tutor.Id, ReservationStatus.Completed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _tutors.GetByIdAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns(tutor);
        _reviews.GetStatsAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns((5m, 1));

        var result = await _service.CreateAsync(
            studentId, new CreateReviewRequest(reservation.Id, 5, "   "), CancellationToken.None);

        Assert.True(result.IsCreated);
        Assert.Null(result.Value!.Comment);
    }

    [Fact]
    public async Task Update_dentro_de_la_ventana_de_24h_actualiza_y_recalcula()
    {
        var studentId = Guid.NewGuid();
        var tutor = CreateTutor();
        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReservationId = Guid.NewGuid(),
            TutorId = tutor.Id,
            StudentId = studentId,
            Stars = 3,
            Comment = "Original",
            CreatedAt = DateTime.UtcNow.AddHours(-2),
        };

        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);
        _tutors.GetByIdAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns(tutor);
        _reviews.GetStatsAsync(tutor.Id, Arg.Any<CancellationToken>()).Returns((5m, 1));

        var result = await _service.UpdateAsync(
            review.Id, studentId, new UpdateReviewRequest(5, "Corregido por error mío"), CancellationToken.None);

        Assert.Equal(5, result.Value!.Stars);
        Assert.Equal("Corregido por error mío", result.Value.Comment);
        Assert.NotNull(result.Value.UpdatedAt);
        await _tutors.Received(1).UpdateAsync(Arg.Any<Tutor>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_pasadas_24h_devuelve_Conflict()
    {
        var studentId = Guid.NewGuid();
        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReservationId = Guid.NewGuid(),
            TutorId = Guid.NewGuid(),
            StudentId = studentId,
            Stars = 3,
            CreatedAt = DateTime.UtcNow.AddHours(-25),
        };

        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);

        var result = await _service.UpdateAsync(
            review.Id, studentId, new UpdateReviewRequest(5, null), CancellationToken.None);

        Assert.True(result.IsConflict);
        Assert.Equal(ReviewErrors.EditWindowExpired, result.ErrorMessage);
    }

    [Fact]
    public async Task Update_de_otro_estudiante_devuelve_Forbidden()
    {
        var review = new Review
        {
            Id = Guid.NewGuid(),
            ReservationId = Guid.NewGuid(),
            TutorId = Guid.NewGuid(),
            StudentId = Guid.NewGuid(),
            Stars = 3,
            CreatedAt = DateTime.UtcNow.AddHours(-1),
        };

        _reviews.GetByIdAsync(review.Id, Arg.Any<CancellationToken>()).Returns(review);

        var result = await _service.UpdateAsync(
            review.Id, Guid.NewGuid(), new UpdateReviewRequest(5, null), CancellationToken.None);

        Assert.True(result.IsForbidden);
    }

    [Fact]
    public async Task GetByTutor_devuelve_nombre_abreviado_del_autor()
    {
        var tutorId = Guid.NewGuid();
        var student = CreateStudent("Mariana Chacón Mora");
        var items = new List<Review>
        {
            new()
            {
                Id = Guid.NewGuid(),
                ReservationId = Guid.NewGuid(),
                TutorId = tutorId,
                StudentId = student.Id,
                Stars = 5,
                Comment = "Muy buena",
                CreatedAt = DateTime.UtcNow,
                Student = student,
            },
        };

        _reviews.GetByTutorAsync(tutorId, 1, 10, Arg.Any<CancellationToken>()).Returns((items, 1));

        var result = await _service.GetByTutorAsync(tutorId, 1, 10, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Mariana C.", result.Items[0].StudentDisplayName);
    }

    [Theory]
    [InlineData("Mariana Chacón Mora", "Mariana C.")]
    [InlineData("Ana Salas", "Ana S.")]
    [InlineData("Pablo", "Pablo")]
    [InlineData("   ", "Estudiante")]
    [InlineData(null, "Estudiante")]
    public void DisplayName_abrevia_el_nombre_completo(string? fullName, string expected)
    {
        Assert.Equal(expected, ReviewService.DisplayName(fullName));
    }

    [Fact]
    public async Task GetMine_devuelve_solo_resenas_del_estudiante()
    {
        var studentId = Guid.NewGuid();
        _reviews.GetByStudentAsync(studentId, Arg.Any<CancellationToken>())
            .Returns(new List<Review>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    ReservationId = Guid.NewGuid(),
                    TutorId = Guid.NewGuid(),
                    StudentId = studentId,
                    Stars = 4,
                    CreatedAt = DateTime.UtcNow,
                },
            });

        var result = await _service.GetMineAsync(studentId, CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(4, result[0].Stars);
    }
}
