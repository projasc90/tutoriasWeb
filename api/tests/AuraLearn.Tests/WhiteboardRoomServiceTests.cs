using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Pizarra colaborativa (ADR-026/027). Lo que se protege aquí es la **autorización**
/// y la **idempotencia del cierre**, no el dibujo:
/// <list type="bullet">
///   <item>Un usuario ajeno a la reserva recibe 404 (nunca 403: no se filtra que la
///   reserva exista — GOTCHA-034).</item>
///   <item>Sin identidad de Firebase vinculada no hay sala: las *rules* comparan
///   `auth.uid` y un `Guid` del API no existe allí.</item>
///   <item>Reintentar `finalize` no duplica la fila ni reduce los trazos guardados.</item>
///   <item>Un log desordenado o con autor ajeno se rechaza antes de persistir.</item>
/// </list>
/// </summary>
public class WhiteboardRoomServiceTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IWhiteboardRoomStore _store = Substitute.For<IWhiteboardRoomStore>();
    private readonly IWhiteboardSessionRepository _sessions = Substitute.For<IWhiteboardSessionRepository>();

    private const string StudentUid = "firebase-student-uid";
    private const string TutorUid = "firebase-tutor-uid";

    private static readonly Guid StudentId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid TutorUserId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");

    private static readonly DateTime StartAt = DateTime.UtcNow.AddMinutes(5);
    private static readonly DateTime EndAt = StartAt.AddHours(1);

    public WhiteboardRoomServiceTests()
    {
        _store.IsConfigured.Returns(true);
        _store.DatabaseUrl.Returns("https://tuthoras-default-rtdb.firebaseio.com");
        _store.SaveGrantAsync(Arg.Any<WhiteboardRoomGrant>(), Arg.Any<CancellationToken>())
            .Returns(true);

        _users.GetByIdAsync(StudentId, Arg.Any<CancellationToken>())
            .Returns(new User { Id = StudentId, Email = "alumno@example.com", FullName = "Alumno", ExternalSubject = StudentUid });
        _users.GetByIdAsync(TutorUserId, Arg.Any<CancellationToken>())
            .Returns(new User { Id = TutorUserId, Email = "tutor@example.com", FullName = "Tutor", ExternalSubject = TutorUid });
    }

    private WhiteboardRoomService CreateService() =>
        new(_reservations, _users, _store, _sessions);

    private static Reservation CreateReservation(ReservationStatus status = ReservationStatus.Confirmed)
    {
        var tutor = new Tutor
        {
            Id = Guid.NewGuid(),
            UserId = TutorUserId,
            Name = "Ana",
            Credentials = "MSc",
            Institutions = ["UCR"],
            Bio = "bio",
            PriceCrc = 10000,
        };

        var slot = new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            Tutor = tutor,
            StartAt = StartAt,
            EndAt = EndAt,
        };

        return new Reservation
        {
            Id = Guid.NewGuid(),
            SlotId = slot.Id,
            Slot = slot,
            StudentId = StudentId,
            Status = status,
            PriceCrc = 10000,
            IdempotencyKey = Guid.NewGuid().ToString(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            CreatedAt = DateTime.UtcNow,
        };
    }

    private void Arrange(Reservation reservation) =>
        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>())
            .Returns(reservation);

    // ── Apertura de la sala ───────────────────────────────────────────

    [Fact]
    public async Task EnsureRoom_del_estudiante_participe_publica_el_grant()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(reservation.Id.ToString("N"), result.Value!.RoomId);
        Assert.Equal($"whiteboard/{reservation.Id:N}", result.Value.RtdbPath);

        await _store.Received(1).SaveGrantAsync(
            Arg.Is<WhiteboardRoomGrant>(g =>
                g.Participants.Contains(StudentUid) &&
                g.Participants.Contains(TutorUid) &&
                g.TutorUid == TutorUid &&
                g.Status == WhiteboardRoomGrant.OpenStatus),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureRoom_del_tutor_dueno_de_la_reserva_funciona()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(TutorUserId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task EnsureRoom_de_un_tercero_devuelve_404_sin_escribir_nada()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(Guid.NewGuid(), reservation.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsNotFound);
        Assert.Equal(WhiteboardErrors.RoomNotFound, result.ErrorCode);
        await _store.DidNotReceiveWithAnyArgs().SaveGrantAsync(default!, default);
    }

    [Fact]
    public async Task EnsureRoom_con_reserva_inexistente_devuelve_404()
    {
        // Sin Arrange: la reserva no existe.
        var result = await CreateService().EnsureRoomAsync(StudentId, Guid.NewGuid(), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task EnsureRoom_con_reserva_no_confirmada_falla()
    {
        var reservation = CreateReservation(ReservationStatus.PendingPayment);
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.ReservationNotConfirmed, result.ErrorCode);
    }

    [Fact]
    public async Task EnsureRoom_antes_de_la_ventana_falla()
    {
        var reservation = CreateReservation();
        // El slot empieza en 5 min: se mueve el inicio para salir de la ventana.
        reservation.Slot.StartAt = DateTime.UtcNow.AddHours(3);
        reservation.Slot.EndAt = reservation.Slot.StartAt.AddHours(1);
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.OutsideWindow, result.ErrorCode);
    }

    [Fact]
    public async Task EnsureRoom_sin_identidad_de_firebase_del_alumno_falla()
    {
        var reservation = CreateReservation();
        Arrange(reservation);
        _users.GetByIdAsync(StudentId, Arg.Any<CancellationToken>())
            .Returns(new User { Id = StudentId, Email = "local@example.com", FullName = "Sin Google" });

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.AccountNotLinked, result.ErrorCode);
    }

    /// <summary>
    /// Regresión del 422 en producción (2026-12-09): el tutor del seed no tiene
    /// `UserId`, así que no tenía identidad de Firebase y la sala se rechazaba
    /// aunque el estudiante (quien abría) sí estuviera vinculado. El solicitante
    /// siempre entra; el otro lado solo si tiene cuenta.
    /// </summary>
    [Fact]
    public async Task EnsureRoom_funciona_si_el_otro_participe_no_tiene_google_vinculado()
    {
        var reservation = CreateReservation();
        reservation.Slot.Tutor.UserId = null; // tutor del seed: sin cuenta de usuario
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        await _store.Received(1).SaveGrantAsync(
            Arg.Is<WhiteboardRoomGrant>(g =>
                g.Participants.Count == 1 && g.Participants[0] == StudentUid),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureRoom_sin_transporte_configurado_devuelve_503()
    {
        _store.IsConfigured.Returns(false);
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().EnsureRoomAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsUnavailable);
        Assert.Equal(WhiteboardErrors.StoreUnavailable, result.ErrorCode);
    }

    // ── Cierre de la sesión ───────────────────────────────────────────

    /// <summary>
    /// El diagnóstico de Admin comprueba **dos** cadenas independientes. Sin la
    /// migración aplicada, dibujar funciona (RTDB) y «Guardar pizarra» devuelve 500;
    /// ese estado debe ser reportable, no adivinable.
    /// </summary>
    [Fact]
    public async Task IsPersistenceReady_refleja_el_estado_de_la_tabla()
    {
        _sessions.IsAvailableAsync(Arg.Any<CancellationToken>()).Returns(false);
        Assert.False(await CreateService().IsPersistenceReadyAsync(CancellationToken.None));

        _sessions.IsAvailableAsync(Arg.Any<CancellationToken>()).Returns(true);
        Assert.True(await CreateService().IsPersistenceReadyAsync(CancellationToken.None));
    }

    /// <summary>
    /// La purga del transporte pasa por el puerto: nada de lógica de vencimiento en el
    /// controller, que es donde se colaría un borrado de salas vivas.
    /// </summary>
    [Fact]
    public async Task PurgeExpiredRooms_devuelve_lo_que_reporta_el_transporte()
    {
        _store.PurgeExpiredAsync(Arg.Any<CancellationToken>()).Returns(7);

        Assert.Equal(7, await CreateService().PurgeExpiredRoomsAsync(CancellationToken.None));
    }

    // ── Consulta del historial (pizarra guardada) ─────────────────────

    private static WhiteboardSession StoredSession(Reservation reservation, string eventsJson) => new()
    {
        Id = Guid.NewGuid(),
        ReservationId = reservation.Id,
        RoomId = reservation.Id.ToString("N"),
        ClosedAt = DateTime.UtcNow.AddHours(-1),
        StrokeCount = 2,
        EventCount = 3,
        EventsJson = eventsJson,
        ClosedByUserId = StudentId,
    };

    [Fact]
    public async Task GetStored_del_estudiante_devuelve_el_log_guardado()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        _sessions.GetByRoomAsync(reservation.Id.ToString("N"), Arg.Any<CancellationToken>())
            .Returns(StoredSession(reservation,
                $$"""
                [
                  {"seq":"0000000001000-0001","type":"stroke","authorUid":"{{StudentUid}}"},
                  {"seq":"0000000001001-0002","type":"hide","authorUid":"{{StudentUid}}"},
                  {"seq":"0000000001002-0003","type":"stroke","authorUid":"{{TutorUid}}"}
                ]
                """));

        var result = await CreateService()
            .GetStoredAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.StrokeCount);
        Assert.Equal(3, result.Value.Events.Count);
        // Los tipos nuevos viajan tal cual: el servidor no los interpreta.
        Assert.Equal("hide", result.Value.Events[1].Type);
    }

    [Fact]
    public async Task GetStored_del_tutor_devuelve_el_log_guardado()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        _sessions.GetByRoomAsync(reservation.Id.ToString("N"), Arg.Any<CancellationToken>())
            .Returns(StoredSession(reservation,
                $$"""[{"seq":"0000000001000-0001","type":"stroke","authorUid":"{{StudentUid}}"}]"""));

        var result = await CreateService()
            .GetStoredAsync(TutorUserId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Events);
    }

    [Fact]
    public async Task GetStored_de_un_tercero_devuelve_404_sin_leer_la_sesion()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService()
            .GetStoredAsync(Guid.NewGuid(), reservation.Id, CancellationToken.None);

        Assert.True(result.IsNotFound);
        // Ni siquiera se consulta la tabla: no hay fila que pueda filtrarse.
        await _sessions.DidNotReceive().GetByRoomAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetStored_sin_cierre_guardado_devuelve_el_codigo_propio()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        _sessions.GetByRoomAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((WhiteboardSession?)null);

        var result = await CreateService()
            .GetStoredAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.False(result.IsNotFound);
        Assert.Equal(WhiteboardErrors.SessionNotSaved, result.ErrorCode);
    }

    [Fact]
    public async Task GetStored_con_json_corrupto_devuelve_la_sesion_sin_eventos()
    {
        // Un log ilegible no debe tumbar la consulta: la UI puede avisar de que la
        // pizarra se guardó pero no se puede mostrar.
        var reservation = CreateReservation();
        Arrange(reservation);

        _sessions.GetByRoomAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(StoredSession(reservation, "{ esto no es un array }"));

        var result = await CreateService()
            .GetStoredAsync(StudentId, reservation.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Events);
        Assert.Equal(2, result.Value.StrokeCount);
    }

    private static List<WhiteboardEventDto> ValidEvents(int strokes = 3) =>
        [.. Enumerable.Range(0, strokes).Select(i => new WhiteboardEventDto(
            $"{1_000 + i:D13}-{StudentUid}",
            "stroke",
            StudentUid))];

    /// <summary>
    /// La goma y deshacer/rehacer viajan como `hide`/`show` sobre trazos ya existentes.
    /// El servidor los trata como opacos: el log es un historial reproducible y el
    /// payload es libre.
    ///
    /// Este test es un **blindaje**: si algún día se endurece `type` a un enum cerrado,
    /// la goma deja de poder guardarse y el síntoma aparecería solo al cerrar la
    /// sesión, no al dibujar.
    /// </summary>
    [Fact]
    public async Task Finalize_acepta_goma_y_deshacer_como_eventos()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var events = new List<WhiteboardEventDto>
        {
            new($"{1_000:D13}-{StudentUid}", "stroke", StudentUid),
            new($"{1_001:D13}-{StudentUid}", "hide", StudentUid),
            new($"{1_002:D13}-{StudentUid}", "show", StudentUid),
            new($"{1_003:D13}-{TutorUid}", "hide", TutorUid),
            new($"{1_004:D13}-{StudentUid}", "clear", StudentUid),
        };

        var result = await CreateService().FinalizeAsync(
            StudentId,
            reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest(events),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        // Solo el trazo cuenta como trazo: las operaciones no inflan el contador.
        Assert.Equal(1, result.Value!.StrokeCount);
        Assert.Equal(5, result.Value.EventCount);
    }

    [Fact]
    public async Task Finalize_guarda_la_sesion_y_marca_la_sala_cerrada()
    {
        var reservation = CreateReservation();
        Arrange(reservation);
        var service = CreateService();

        var result = await service.FinalizeAsync(
            StudentId,
            reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest(ValidEvents()),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value!.StrokeCount);
        Assert.Equal(3, result.Value.EventCount);

        await _sessions.Received(1).AddAsync(
            Arg.Is<WhiteboardSession>(s => s.ReservationId == reservation.Id && s.StrokeCount == 3),
            Arg.Any<CancellationToken>());
        await _store.Received(1).MarkClosedAsync(reservation.Id.ToString("N"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Finalize_reintentado_con_el_mismo_log_no_duplica_ni_modifica()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var existing = new WhiteboardSession
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            RoomId = reservation.Id.ToString("N"),
            ClosedAt = DateTime.UtcNow.AddMinutes(-5),
            StrokeCount = 3,
            EventCount = 3,
            EventsJson = "[]",
            ClosedByUserId = StudentId,
        };
        _sessions.GetByRoomAsync(existing.RoomId, Arg.Any<CancellationToken>()).Returns(existing);

        var result = await CreateService().FinalizeAsync(
            StudentId, existing.RoomId, new FinalizeWhiteboardRequest(ValidEvents()), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(existing.Id, result.Value!.Id);
        await _sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _sessions.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task Finalize_con_log_mas_completo_reemplaza_el_guardado()
    {
        // Caso del cierre brusco: la Cloud Function guardó el checkpoint (2 trazos) y
        // después llega el log real del cliente (5 trazos).
        var reservation = CreateReservation();
        Arrange(reservation);

        var existing = new WhiteboardSession
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            RoomId = reservation.Id.ToString("N"),
            ClosedAt = DateTime.UtcNow.AddMinutes(-2),
            StrokeCount = 2,
            EventCount = 2,
            EventsJson = "[]",
            ClosedByUserId = StudentId,
        };
        _sessions.GetByRoomAsync(existing.RoomId, Arg.Any<CancellationToken>()).Returns(existing);

        var result = await CreateService().FinalizeAsync(
            StudentId, existing.RoomId, new FinalizeWhiteboardRequest(ValidEvents(5)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value!.StrokeCount);
        await _sessions.Received(1).UpdateAsync(
            Arg.Is<WhiteboardSession>(s => s.StrokeCount == 5), Arg.Any<CancellationToken>());
        await _sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Finalize_de_un_tercero_devuelve_404()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().FinalizeAsync(
            Guid.NewGuid(), reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest(ValidEvents()), CancellationToken.None);

        Assert.True(result.IsNotFound);
        await _sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Finalize_con_seq_no_creciente_rechaza_el_log()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var events = new List<WhiteboardEventDto>
        {
            new("0000000000002-x", "stroke", StudentUid),
            new("0000000000001-y", "stroke", StudentUid),
        };

        var result = await CreateService().FinalizeAsync(
            StudentId, reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest(events), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.EventsOutOfOrder, result.ErrorCode);
        await _sessions.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Finalize_con_autor_ajeno_al_log_rechaza_el_log()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var events = new List<WhiteboardEventDto>
        {
            new("0000000000001-x", "stroke", "uid-de-otra-persona"),
        };

        var result = await CreateService().FinalizeAsync(
            StudentId, reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest(events), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.EventsForeignAuthor, result.ErrorCode);
    }

    [Fact]
    public async Task Finalize_sin_eventos_es_invalido()
    {
        var reservation = CreateReservation();
        Arrange(reservation);

        var result = await CreateService().FinalizeAsync(
            StudentId, reservation.Id.ToString("N"),
            new FinalizeWhiteboardRequest([]), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(WhiteboardErrors.EventsInvalid, result.ErrorCode);
    }

    [Fact]
    public async Task Finalize_con_room_id_mal_formado_devuelve_404()
    {
        var result = await CreateService().FinalizeAsync(
            StudentId, "no-es-un-guid", new FinalizeWhiteboardRequest(ValidEvents()), CancellationToken.None);

        Assert.True(result.IsNotFound);
    }
}
