using System.Text.Json.Nodes;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using AuraLearn.Infrastructure.Integrations;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Regresión del canal de sesión (ADR-017). Dos frentes:
/// <list type="number">
///   <item>El coordinador nunca lanza y respeta la idempotencia: un corte de
///   Google no puede tumbar la confirmación de un pago.</item>
///   <item>Los helpers del payload/extract del proveedor, que son la parte que
///   más fácilmente se rompe al cambiar de proveedor.</item>
/// </list>
/// </summary>
public class ReservationMeetCoordinatorTests
{
    private readonly IMeetingScheduler _scheduler = Substitute.For<IMeetingScheduler>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ITutorRepository _tutors = Substitute.For<ITutorRepository>();
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();

    private static readonly Tutor _tutor = new()
    {
        Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
        UserId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Name = "Dr. Carlos Solano",
        Credentials = "PhD Matemáticas",
        Institutions = ["UCR"],
        Bio = "Mock",
        PriceCrc = 14500,
        VerificationStatus = VerificationStatus.Verified,
        TimeZoneId = "America/Costa_Rica",
    };

    private static Reservation CreateReservation(
        ReservationStatus status = ReservationStatus.Confirmed,
        string? meetLink = null) => new()
    {
        Id = Guid.NewGuid(),
        SlotId = Guid.NewGuid(),
        StudentId = Guid.NewGuid(),
        Status = status,
        PriceCrc = 14500,
        IdempotencyKey = Guid.NewGuid().ToString(),
        ExpiresAt = DateTime.UtcNow.AddMinutes(60),
        CreatedAt = DateTime.UtcNow,
        MeetLink = meetLink,
    };

    private static Slot CreateSlot(Reservation reservation) => new()
    {
        Id = reservation.SlotId,
        TutorId = _tutor.Id,
        StartAt = DateTime.UtcNow.Date.AddDays(2).AddHours(16),
        EndAt = DateTime.UtcNow.Date.AddDays(2).AddHours(17),
        Tutor = _tutor,
    };

    private ReservationMeetCoordinator CreateCoordinator() =>
        new(_scheduler, _users, _tutors, _reservations);

    private static User Student(string email, string fullName) => new()
    {
        Id = Guid.NewGuid(),
        Email = email,
        FullName = fullName,
        CreatedAt = DateTime.UtcNow,
    };

    // ── Nunca agenda una reserva sin pagar ───────────────────────────

    [Fact]
    public async Task TryEnsure_ignora_reservas_no_confirmadas()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation(ReservationStatus.PendingPayment);
        _scheduler.IsConfigured.Returns(true);

        var created = await coordinator.TryEnsureAsync(reservation, CancellationToken.None, CreateSlot(reservation));

        Assert.False(created);
        await _scheduler.DidNotReceiveWithAnyArgs().CreateEventAsync(default!, default);
        await _reservations.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    // ── Idempotencia: no se recrea el evento ────────────────────────

    [Fact]
    public async Task TryEnsure_no_llama_al_proveedor_si_ya_hay_enlace()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation(meetLink: "https://meet.google.com/abc-defg-hij");
        _scheduler.IsConfigured.Returns(true);

        var created = await coordinator.TryEnsureAsync(reservation, CancellationToken.None, CreateSlot(reservation));

        Assert.True(created);
        await _scheduler.DidNotReceiveWithAnyArgs().CreateEventAsync(default!, default);
    }

    // ── Creación correcta + invitaciones ────────────────────────────

    [Fact]
    public async Task TryEnsure_persiste_el_enlace_y_el_id_del_evento()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation();
        var slot = CreateSlot(reservation);
        var student = Student("estudiante@ucr.ac.cr", "Mariana Castro");

        _scheduler.IsConfigured.Returns(true);
        _users.GetByIdAsync(reservation.StudentId, Arg.Any<CancellationToken>()).Returns(student);
        _users.GetByIdAsync(_tutor.UserId!.Value, Arg.Any<CancellationToken>())
            .Returns(Student("tutor@ucr.ac.cr", "Carlos Solano"));
        _scheduler.CreateEventAsync(Arg.Any<MeetingRequest>(), Arg.Any<CancellationToken>())
            .Returns(MeetingCreationResult.Ok("https://meet.google.com/xxx-yyyy-zzz", "event-123"));

        MeetingRequest? captured = null;
        _scheduler.When(s => s.CreateEventAsync(Arg.Any<MeetingRequest>(), Arg.Any<CancellationToken>()))
            .Do(call => captured = call.Arg<MeetingRequest>());

        var created = await coordinator.TryEnsureAsync(reservation, CancellationToken.None, slot);

        Assert.True(created);
        Assert.Equal("https://meet.google.com/xxx-yyyy-zzz", reservation.MeetLink);
        Assert.Equal("event-123", reservation.MeetEventId);
        Assert.NotNull(reservation.MeetCreatedAt);
        Assert.Null(reservation.MeetSyncError);
        await _reservations.Received(1).UpdateAsync(reservation, Arg.Any<CancellationToken>());

        // Invitación por correo a estudiante y tutor (decisión del usuario).
        Assert.NotNull(captured);
        Assert.Contains(captured!.Attendees, a => a.Email == "estudiante@ucr.ac.cr");
        Assert.Contains(captured.Attendees, a => a.Email == "tutor@ucr.ac.cr");
        Assert.Equal("America/Costa_Rica", captured.TimeZoneId);
    }

    // ── Fallo del proveedor: se confirmó el pago igual ──────────────

    [Fact]
    public async Task TryEnsure_persiste_el_error_sin_lanzar_ni_cambiar_estado()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation();
        _scheduler.IsConfigured.Returns(true);
        _users.GetByIdAsync(reservation.StudentId, Arg.Any<CancellationToken>())
            .Returns(Student("estudiante@ucr.ac.cr", "Mariana Castro"));
        _scheduler.CreateEventAsync(Arg.Any<MeetingRequest>(), Arg.Any<CancellationToken>())
            .Returns(MeetingCreationResult.Failed("Google Calendar: 403 Forbidden"));

        var created = await coordinator.TryEnsureAsync(reservation, CancellationToken.None, CreateSlot(reservation));

        Assert.False(created);
        Assert.Null(reservation.MeetLink);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Equal("Google Calendar: 403 Forbidden", reservation.MeetSyncError);
    }

    // ── Proveedor apagado: no escribe nada en la reserva ────────────

    [Fact]
    public async Task TryEnsure_no_toca_la_reserva_si_no_hay_credenciales()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation();
        _scheduler.IsConfigured.Returns(false);

        var created = await coordinator.TryEnsureAsync(reservation, CancellationToken.None, CreateSlot(reservation));

        Assert.False(created);
        Assert.False(coordinator.IsConfigured);
        Assert.Null(reservation.MeetLink);
        Assert.Null(reservation.MeetSyncError);
        await _reservations.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        await _scheduler.DidNotReceiveWithAnyArgs().CreateEventAsync(default!, default);
    }

    // ── Borrado al cancelar ────────────────────────────────────────

    [Fact]
    public async Task TryDelete_limpia_las_referencias_cuando_el_evento_se_borra()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation(meetLink: "https://meet.google.com/aaa-bbbb-ccc");
        reservation.MeetEventId = "event-123";
        _scheduler.IsConfigured.Returns(true);
        _scheduler.DeleteEventAsync("event-123", Arg.Any<CancellationToken>())
            .Returns(MeetingDeletionResult.Ok());

        await coordinator.TryDeleteAsync(reservation, CancellationToken.None);

        Assert.Null(reservation.MeetLink);
        Assert.Null(reservation.MeetEventId);
        Assert.Null(reservation.MeetSyncError);
    }

    [Fact]
    public async Task TryDelete_no_hace_nada_sin_evento_remoto()
    {
        var coordinator = CreateCoordinator();
        var reservation = CreateReservation();

        await coordinator.TryDeleteAsync(reservation, CancellationToken.None);

        await _scheduler.DidNotReceiveWithAnyArgs().DeleteEventAsync(default!, default);
        await _reservations.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}

/// <summary>
/// Contrato REST de Google Calendar: el body del insert y la extracción del
/// enlace de Meet. Sin red, con HttpClient simulado no haría falta.
/// </summary>
public class GoogleCalendarPayloadTests
{
    private static MeetingRequest CreateRequest(params MeetingAttendee[] attendees) => new(
        Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
        "Tutoría con Dr. Carlos Solano — TutHoras",
        "Sesión 1-a-1",
        new DateTime(2026, 12, 5, 16, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 12, 5, 17, 0, 0, DateTimeKind.Utc),
        "America/Costa_Rica",
        attendees);

    [Fact]
    public void BuildPayload_pide_conferencia_de_meet_y_respeta_la_zona()
    {
        var request = CreateRequest(
            new MeetingAttendee("estudiante@ucr.ac.cr", "Mariana C."),
            new MeetingAttendee("tutor@ucr.ac.cr", null));

        var json = JsonNode.Parse(
            GoogleCalendarMeetingScheduler.BuildCreateEventPayload(request, "req-1"))!;

        Assert.Equal(
            "hangoutsMeet",
            json["conferenceData"]!["createRequest"]!["conferenceSolutionKey"]!["type"]!.GetValue<string>());
        Assert.Equal("req-1", json["conferenceData"]!["createRequest"]!["requestId"]!.GetValue<string>());
        Assert.Equal("America/Costa_Rica", json["start"]!["timeZone"]!.GetValue<string>());
        Assert.Equal("2026-12-05T16:00:00Z", json["start"]!["dateTime"]!.GetValue<string>());
        Assert.Equal("2026-12-05T17:00:00Z", json["end"]!["dateTime"]!.GetValue<string>());

        var attendees = json["attendees"]!.AsArray();
        Assert.Equal(2, attendees.Count);
        Assert.Equal("estudiante@ucr.ac.cr", attendees[0]!["email"]!.GetValue<string>());
        Assert.Null(attendees[1]!["displayName"]);
    }

    [Fact]
    public void ExtractJoinUrl_toma_el_primer_entry_point_de_video()
    {
        var conferenceData = JsonNode.Parse("""
            {
              "entryPoints": [
                { "entryPointType": "phone", "uri": "tel:+1-555-0100" },
                { "entryPointType": "video", "uri": "https://meet.google.com/abc-defg-hij" },
                { "entryPointType": "more", "uri": "https://meet.google.com/abc-defg-hij?hs=224" }
              ]
            }
            """);

        Assert.Equal(
            "https://meet.google.com/abc-defg-hij",
            GoogleCalendarMeetingScheduler.ExtractJoinUrl(conferenceData));
    }

    [Fact]
    public void ExtractJoinUrl_devuelve_null_si_la_conferencia_no_esta_lista()
    {
        // Google materializa la conferencia de forma asíncrona (status pending).
        var conferenceData = JsonNode.Parse("""{ "createRequest": { "status": { "statusCode": "pending" } } }""");

        Assert.Null(GoogleCalendarMeetingScheduler.ExtractJoinUrl(conferenceData));
        Assert.Null(GoogleCalendarMeetingScheduler.ExtractJoinUrl(null));
    }
}
