using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests del servicio de reservas (TDD: escritos antes de la implementacion).
/// Cubren: crear, replay idempotente, 409 slot ocupado, comprobante, cancelacion 12h.
/// </summary>
public class ReservationServiceTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly ISlotRepository _slots = Substitute.For<ISlotRepository>();
    private readonly IWalletRepository _wallet = Substitute.For<IWalletRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IBookingRulesRepository _bookingRules = Substitute.For<IBookingRulesRepository>();
    private readonly ReservationService _service;

    // Tutor mock para el slot de prueba
    private static readonly Tutor _tutor = new()
    {
        Id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301"),
        Name = "Dr. Carlos Solano",
        Credentials = "PhD",
        Institutions = ["UCR"],
        Bio = "Mock tutor",
        PriceCrc = 14500,
        Subjects = ["Cálculo I", "Cálculo II"],
        VerificationStatus = VerificationStatus.Verified,
    };

    private static Slot CreateSlot(DateTime? startAt = null) => new()
    {
        Id = Guid.NewGuid(),
        TutorId = _tutor.Id,
        StartAt = startAt ?? DateTime.UtcNow.Date.AddDays(1).AddHours(10),
        EndAt = (startAt ?? DateTime.UtcNow.Date.AddDays(1).AddHours(10)).AddHours(1),
        Tutor = _tutor,
    };

    private static Reservation CreateReservation(
        Guid slotId,
        Guid studentId,
        ReservationStatus status = ReservationStatus.PendingPayment,
        DateTime? expiresAt = null) => new()
    {
        Id = Guid.NewGuid(),
        SlotId = slotId,
        StudentId = studentId,
        Status = status,
        PriceCrc = 14500,
        IdempotencyKey = Guid.NewGuid().ToString(),
        ExpiresAt = expiresAt ?? DateTime.UtcNow.AddMinutes(60),
        CreatedAt = DateTime.UtcNow,
    };

    /// <summary>
    /// Slot cuyo tutor TIENE cuenta de usuario: la cancelación por el tutor se
    /// autoriza contra <c>Slot.Tutor.UserId</c>, así que el mock de <c>_tutor</c>
    /// (sin usuario) no sirve y se construye uno por test para no compartir estado.
    /// </summary>
    private static Slot CreateTutorSlot(Guid tutorUserId, DateTime? startAt = null)
    {
        var start = startAt ?? DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        return new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = _tutor.Id,
            StartAt = start,
            EndAt = start.AddHours(1),
            Tutor = new Tutor
            {
                Id = _tutor.Id,
                Name = _tutor.Name,
                Credentials = _tutor.Credentials,
                Institutions = _tutor.Institutions,
                Bio = _tutor.Bio,
                PriceCrc = _tutor.PriceCrc,
                Subjects = ["Cálculo I"],
                VerificationStatus = VerificationStatus.Verified,
                UserId = tutorUserId,
            },
        };
    }

    public ReservationServiceTests()
    {
        _service = new ReservationService(
            _reservations, _slots, _wallet, new SinpeConfig("88888888"),
            new SinpeComprobanteValidator(), _bookingRules,
            TestMeetCoordinator.Disabled(_reservations, _users),
            Substitute.For<IFileStorage>(),
            TestSinpeAccounts.Empty());
    }

    // --- Creacion: replay idempotente ---

    [Fact]
    public async Task CreateReservation_replay_con_misma_idempotency_key_devuelve_200_existente()
    {
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();
        var existing = CreateReservation(slot.Id, studentId);
        var key = existing.IdempotencyKey;

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetByIdempotencyKeyAsync(key, Arg.Any<CancellationToken>()).Returns(existing);

        var result = await _service.CreateAsync(studentId, new CreateReservationRequest(slot.Id, key, Subject: "Cálculo I"), default);

        Assert.True(result.IsFound);
        Assert.Equal(existing.Id, result.Value!.Id);
        await _reservations.DidNotReceive().AddAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    // --- Creacion: slot no existe ---

    [Fact]
    public async Task CreateReservation_slot_no_existe_devuelve_NotFound()
    {
        _slots.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Slot?)null);

        var result = await _service.CreateAsync(Guid.NewGuid(), new CreateReservationRequest(Guid.NewGuid(), "key"), default);

        Assert.True(result.IsNotFound);
    }

    // --- Creacion: slot ya reservado activamente (indice unico parcial) ---

    [Fact]
    public async Task CreateReservation_slot_ya_activo_devuelve_Conflict()
    {
        var slot = CreateSlot();
        var existing = CreateReservation(slot.Id, Guid.NewGuid());

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(existing);

        var result = await _service.CreateAsync(Guid.NewGuid(), new CreateReservationRequest(slot.Id, "new-key", Subject: "Cálculo I"), default);

        Assert.True(result.IsConflict);
    }

    // --- Cancelacion 12h o mas: acredita monedero ---

    [Fact]
    public async Task Cancel_con_12h_o_mas_credita_wallet()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddDays(1).AddHours(10)); // manana 10:00
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed,
            expiresAt: DateTime.UtcNow.AddMinutes(60));

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _wallet.GetBalanceAsync(studentId, Arg.Any<CancellationToken>()).Returns(0);

        var result = await _service.CancelAsync(reservation.Id, studentId, default);

        // Regla de negocio: 12h o mas -> credito al monedero
        Assert.True(result.IsDecided || result.IsFound);
        await _wallet.Received(1).AddAsync(
            Arg.Is<WalletEntry>(w => w.UserId == studentId && w.AmountCrc == 14500),
            Arg.Any<CancellationToken>());
    }

    // --- Cancelacion menos de 12h: sin reembolso ---

    [Fact]
    public async Task Cancel_menos_de_12h_no_acredita_wallet()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddHours(3)); // en 3 horas
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _wallet.GetBalanceAsync(studentId, Arg.Any<CancellationToken>()).Returns(0);

        var result = await _service.CancelAsync(reservation.Id, studentId, default);

        // Menos de 12h -> sin reembolso -> no se llama wallet.AddAsync
        Assert.True(result.IsDecided || result.IsFound);
        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    // --- PaymentInfo usa el receptor de configuracion (no hardcode) ---

    [Fact]
    public async Task CreateReservation_devuelve_el_receptor_configurado()
    {
        var service = new ReservationService(
            _reservations, _slots, _wallet, new SinpeConfig("89997777"), new SinpeComprobanteValidator(), _bookingRules,
            TestMeetCoordinator.Disabled(_reservations, _users),
            Substitute.For<IFileStorage>(),
            TestSinpeAccounts.Empty());
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetByIdempotencyKeyAsync("key-conf", Arg.Any<CancellationToken>())
            .Returns((Reservation?)null);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>())
            .Returns((Reservation?)null);

        var result = await service.CreateAsync(
            studentId, new CreateReservationRequest(slot.Id, "key-conf", Subject: "Cálculo I"), default);

        Assert.True(result.IsCreated);
        Assert.Equal("89997777", result.Value!.PaymentInfo!.ReceptorPhone);
    }

    // --- Ventana de pago definida por el Admin (booking_rules) ---

    [Fact]
    public async Task Create_usa_la_ventana_de_pago_de_la_bd()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules { PaymentWindowMinutes = 30 });
        var slot = CreateSlot();
        Reservation? captured = null;
        await _reservations.AddAsync(Arg.Do<Reservation>(r => captured = r), Arg.Any<CancellationToken>());
        _reservations.GetByIdempotencyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        await _service.CreateAsync(Guid.NewGuid(), new CreateReservationRequest(slot.Id, "key-ventana", Subject: "Cálculo I"), default);

        // ExpiresAt = ahora + 30 min (no el default de 60)
        var minutos = (captured!.ExpiresAt - DateTime.UtcNow).TotalMinutes;
        Assert.InRange(minutos, 28, 31);
    }

    [Fact]
    public async Task Create_sin_fila_de_reglas_usa_el_default_de_60_min()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns((BookingRules?)null);
        var slot = CreateSlot();
        Reservation? captured = null;
        await _reservations.AddAsync(Arg.Do<Reservation>(r => captured = r), Arg.Any<CancellationToken>());
        _reservations.GetByIdempotencyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        await _service.CreateAsync(Guid.NewGuid(), new CreateReservationRequest(slot.Id, "key-default", Subject: "Cálculo I"), default);

        var minutos = (captured!.ExpiresAt - DateTime.UtcNow).TotalMinutes;
        Assert.InRange(minutos, 58, 61);
    }

    // --- Anticipacion de cancelacion definida por el Admin (booking_rules) ---

    [Fact]
    public async Task Cancel_con_regla_24h_y_20h_restantes_no_acredita_wallet()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules { CancellationNoticeHours = 24 });
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddHours(20)); // faltan 20 h (< 24 h)
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        await _service.CancelAsync(reservation.Id, studentId, default);

        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_con_regla_24h_y_30h_restantes_credita_wallet()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules { CancellationNoticeHours = 24 });
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddHours(30)); // faltan 30 h (≥ 24 h)
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        await _service.CancelAsync(reservation.Id, studentId, default);

        await _wallet.Received(1).AddAsync(
            Arg.Is<WalletEntry>(w => w.UserId == studentId && w.Reason == WalletEntryReason.CancellationCredit),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_sin_fila_de_reglas_usa_el_default_de_12h()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns((BookingRules?)null);
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddHours(13)); // 13 h ≥ default 12 h
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        await _service.CancelAsync(reservation.Id, studentId, default);

        await _wallet.Received(1).AddAsync(
            Arg.Is<WalletEntry>(w => w.UserId == studentId),
            Arg.Any<CancellationToken>());
    }

    // --- Cancelacion: estado terminal -> 409 ---

    [Fact]
    public async Task Cancel_estado_terminal_devuelve_Conflict()
    {
        var studentId = Guid.NewGuid();
        var reservation = CreateReservation(Guid.NewGuid(), studentId, ReservationStatus.Cancelled);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.CancelAsync(reservation.Id, studentId, default);

        Assert.True(result.IsConflict);
    }

    // --- Cancelación por el tutor: contrato nuevo (justificación obligatoria) ---

    [Fact]
    public async Task CancelByTutor_reserva_inexistente_NotFound()
    {
        _reservations.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Reservation?)null);

        var result = await _service.CancelByTutorAsync(
            Guid.NewGuid(), Guid.NewGuid(),
            new CancelReservationByTutorRequest { Reason = "Me enfermé y no puedo atender." }, default);

        Assert.True(result.IsNotFound);
    }

    [Fact]
    public async Task CancelByTutor_de_otro_tutor_Forbidden()
    {
        var slot = CreateTutorSlot(Guid.NewGuid());
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, Guid.NewGuid(), // usuario ajeno al slot
            new CancelReservationByTutorRequest { Reason = "No puedo atender esa hora." }, default);

        Assert.True(result.IsForbidden);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public async Task CancelByTutor_motivo_corto_Invalid()
    {
        var tutorUserId = Guid.NewGuid();
        var slot = CreateTutorSlot(tutorUserId);
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, tutorUserId,
            new CancelReservationByTutorRequest { Reason = "no" }, default);

        Assert.True(result.IsInvalid);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public async Task CancelByTutor_estado_terminal_Conflict()
    {
        var tutorUserId = Guid.NewGuid();
        var slot = CreateTutorSlot(tutorUserId);
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.Cancelled);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, tutorUserId,
            new CancelReservationByTutorRequest { Reason = "Ya no puedo atender la sesión." }, default);

        Assert.True(result.IsConflict);
    }

    [Fact]
    public async Task CancelByTutor_confirmada_reembolsa_integro_al_estudiante()
    {
        var tutorUserId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        // Faltan 2 h: por debajo de la ventana de 12 h del estudiante y aun así reembolsa,
        // porque la causa de la cancelación es del tutor.
        var slot = CreateTutorSlot(tutorUserId, DateTime.UtcNow.AddHours(2));
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, tutorUserId,
            new CancelReservationByTutorRequest { Reason = "  Tuve una emergencia familiar.  " }, default);

        Assert.True(result.IsDecided);
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        // El motivo se guarda recortado y viaja en el DTO que verá el estudiante.
        Assert.Equal("Tuve una emergencia familiar.", reservation.CancellationReason);
        Assert.Equal("Tuve una emergencia familiar.", result.Value!.CancellationReason);

        await _wallet.Received(1).AddAsync(
            Arg.Is<WalletEntry>(w => w.UserId == studentId
                                  && w.AmountCrc == 14500
                                  && w.Reason == WalletEntryReason.TutorCancellationRefund),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelByTutor_pendiente_de_pago_no_reembolsa()
    {
        var tutorUserId = Guid.NewGuid();
        var slot = CreateTutorSlot(tutorUserId, DateTime.UtcNow.AddHours(2));
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.PendingPayment);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, tutorUserId,
            new CancelReservationByTutorRequest { Reason = "Se me cruzó otra tutoría." }, default);

        Assert.True(result.IsDecided);
        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        // Sin pago confirmado no hay dinero que devolver.
        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelByTutor_confirmada_ya_vencida_Invalid()
    {
        var tutorUserId = Guid.NewGuid();
        var slot = CreateTutorSlot(tutorUserId, DateTime.UtcNow.AddHours(-2));
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelByTutorAsync(
            reservation.Id, tutorUserId,
            new CancelReservationByTutorRequest { Reason = "No pude conectarme a tiempo." }, default);

        // Una sesión ya dada se completa, no se cancela: si no, el tutor no cobra.
        Assert.True(result.IsInvalid);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    // --- SubmitComprobante: monto incorrecto -> 422 ---

    [Fact]
    public async Task SubmitComprobante_monto_incorrecto_devuelve_Invalid()
    {
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, Guid.NewGuid());

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        // Monto diferente al de la reserva (14500)
        var result = await _service.SubmitComprobanteAsync(
            reservation.Id, new SubmitComprobanteRequest("CONF123", 9999, null), default);

        Assert.True(result.IsInvalid);
    }

    // --- SubmitComprobante: replay del mismo comprobante -> 409 ---

    [Fact]
    public async Task SubmitComprobante_numero_reutilizado_devuelve_Conflict()
    {
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, Guid.NewGuid());
        // Otra reserva (id distinto) YA usó este nº de confirmación
        var otraReserva = CreateReservation(slot.Id, Guid.NewGuid());
        otraReserva.ConfirmationNumber = "CONF123";

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _reservations.GetByConfirmationNumberAsync("CONF123", Arg.Any<CancellationToken>())
            .Returns(otraReserva);

        var result = await _service.SubmitComprobanteAsync(
            reservation.Id, new SubmitComprobanteRequest("CONF123", 14500, null), default);

        Assert.True(result.IsConflict);
    }

    // --- SubmitComprobante: reserva no PendingPayment -> 409 ---

    [Fact]
    public async Task SubmitComprobante_reserva_no_PendingPayment_devuelve_Conflict()
    {
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.Confirmed);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.SubmitComprobanteAsync(
            reservation.Id, new SubmitComprobanteRequest("CONF123", 14500, null), default);

        Assert.True(result.IsConflict);
    }

    // --- Temas de la sesión escritos en el checkout ---

    [Fact]
    public async Task UpdateTopics_guarda_el_texto_del_estudiante()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.PendingPayment);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.UpdateTopicsAsync(
            reservation.Id, studentId, new UpdateReservationTopicsRequest("  Derivadas  "), default);

        Assert.True(result.IsFound);
        Assert.Equal("Derivadas", reservation.Topics);
        Assert.Equal("Derivadas", result.Value!.Topics);
        await _reservations.Received(1).UpdateAsync(reservation, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateTopics_con_texto_vacio_borra_los_temas()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);
        reservation.Topics = "Temas viejos";

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.UpdateTopicsAsync(
            reservation.Id, studentId, new UpdateReservationTopicsRequest("   "), default);

        Assert.True(result.IsFound);
        Assert.Null(reservation.Topics);
    }

    [Fact]
    public async Task UpdateTopics_de_otro_estudiante_devuelve_Forbidden()
    {
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, Guid.NewGuid(), ReservationStatus.PendingPayment);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.UpdateTopicsAsync(
            reservation.Id, Guid.NewGuid(), new UpdateReservationTopicsRequest("Robo"), default);

        Assert.True(result.IsForbidden);
        await _reservations.DidNotReceive().UpdateAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateTopics_en_reserva_cancelada_devuelve_Conflict()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Cancelled);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.UpdateTopicsAsync(
            reservation.Id, studentId, new UpdateReservationTopicsRequest("Tarde"), default);

        Assert.True(result.IsConflict);
    }

    [Fact]
    public async Task UpdateTopics_con_mas_de_300_caracteres_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.PendingPayment);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);

        var result = await _service.UpdateTopicsAsync(
            reservation.Id, studentId,
            new UpdateReservationTopicsRequest(new string('x', 301)), default);

        Assert.True(result.IsInvalid);
    }

    // --- Cancelacion en PendingPayment: nunca credita monedero (no hubo pago) ---

    [Fact]
    public async Task Cancel_en_PendingPayment_no_credita_wallet()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddDays(2)); // ≥12h
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.PendingPayment);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CancelAsync(reservation.Id, studentId, default);

        // La reserva nunca pagó: cancelarla no puede generar crédito
        Assert.True(result.IsDecided);
        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    // --- Expiracion perezosa (ADR-005): al leer/crear, sin worker ---

    [Fact]
    public async Task GetByStudent_reserva_vencida_sin_comprobante_pasa_a_Expired()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var vencida = CreateReservation(
            slot.Id, studentId, ReservationStatus.PendingPayment,
            expiresAt: DateTime.UtcNow.AddMinutes(-1)); // ya venció
        _reservations.GetByStudentAsync(studentId, Arg.Any<CancellationToken>()).Returns(new List<Reservation> { vencida });
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.GetByStudentAsync(studentId, default);

        Assert.All(result, r => Assert.Equal(ReservationStatus.Expired, r.Status));
        await _reservations.Received(1).UpdateAsync(
            Arg.Is<Reservation>(r => r.Status == ReservationStatus.Expired), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_reserva_vencida_con_comprobante_NO_expira()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var pagada = CreateReservation(
            slot.Id, studentId, ReservationStatus.PendingPayment,
            expiresAt: DateTime.UtcNow.AddMinutes(-1));
        pagada.ConfirmationNumber = "SMOKE-CONF-0001"; // comprobante en cola del admin
        _reservations.GetByIdAsync(pagada.Id, Arg.Any<CancellationToken>()).Returns(pagada);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.GetByIdAsync(pagada.Id, studentId, false, default);

        // El dinero ya se transfirió: la decisión la tiene el Admin, no la ventana
        Assert.True(result.IsFound);
        Assert.Equal(ReservationStatus.PendingPayment, result.Value!.Status);
        await _reservations.DidNotReceive().UpdateAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateReservation_slot_con_reserva_vencida_sin_comprobante_permite_nueva()
    {
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();
        var vencida = CreateReservation(
            slot.Id, Guid.NewGuid(), ReservationStatus.PendingPayment,
            expiresAt: DateTime.UtcNow.AddMinutes(-1));

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(vencida);
        _reservations.GetByIdempotencyKeyAsync("key-nueva", Arg.Any<CancellationToken>())
            .Returns((Reservation?)null);

        var result = await _service.CreateAsync(studentId, new CreateReservationRequest(slot.Id, "key-nueva", Subject: "Cálculo I"), default);

        // La vencida pasa a Expired (libera el índice parcial) y la nueva se crea
        Assert.True(result.IsCreated);
        await _reservations.Received(1).UpdateAsync(
            Arg.Is<Reservation>(r => r.Status == ReservationStatus.Expired), Arg.Any<CancellationToken>());
        await _reservations.Received(1).AddAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    // --- Pago con saldo del monedero (solo pago total; ADR-006) ---

    [Fact]
    public async Task CreateReservation_con_saldo_suficiente_y_useWallet_devuelve_Confirmed_y_debita()
    {
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetByIdempotencyKeyAsync("key-wallet", Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _wallet.TryDebitAsync(studentId, 14500, Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.CreateAsync(
            studentId, new CreateReservationRequest(slot.Id, "key-wallet", UseWalletBalance: true, Subject: "Cálculo I"), default);

        // Pago con saldo: la reserva se persiste, luego el débito atómico confirma
        Assert.True(result.IsCreated);
        Assert.Equal(ReservationStatus.Confirmed, result.Value!.Status);
        Assert.Null(result.Value!.PaymentInfo);
        await _wallet.Received(1).TryDebitAsync(
            studentId, 14500, Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        // La reserva se persiste una única vez (antes del débito); la confirmación
        // es una actualización posterior. El estado histórico del objeto compartido
        // es observable solo por UpdateAsync (el objeto quedó en Confirmed).
        await _reservations.Received(1).AddAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
        await _reservations.Received(1).UpdateAsync(
            Arg.Is<Reservation>(r => r.Status == ReservationStatus.Confirmed), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateReservation_con_saldo_insuficiente_hace_fallback_a_SINPE()
    {
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetByIdempotencyKeyAsync("key-wallet2", Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _wallet.TryDebitAsync(studentId, 14500, Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _service.CreateAsync(
            studentId, new CreateReservationRequest(slot.Id, "key-wallet2", UseWalletBalance: true, Subject: "Cálculo I"), default);

        // Fallback: flujo SINPE normal con PaymentInfo (sin confirmación)
        Assert.True(result.IsCreated);
        Assert.Equal(ReservationStatus.PendingPayment, result.Value!.Status);
        Assert.NotNull(result.Value!.PaymentInfo);
        await _reservations.Received(1).AddAsync(
            Arg.Is<Reservation>(r => r.Status == ReservationStatus.PendingPayment), Arg.Any<CancellationToken>());
        await _reservations.DidNotReceive().UpdateAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
    }

    // --- Comisión fija de servicio (cargo al estudiante) ---

    [Fact]
    public async Task Create_con_cargo_fijo_lo_congela_y_lo_suma_al_monto_del_pago()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules
        {
            PlatformFeeCrc = 500,
            PlatformFeeDescription = "Comisión de servicio",
        });
        var slot = CreateSlot();
        Reservation? captured = null;
        await _reservations.AddAsync(Arg.Do<Reservation>(r => captured = r), Arg.Any<CancellationToken>());
        _reservations.GetByIdempotencyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReservationRequest(slot.Id, "key-fee", Subject: "Cálculo I"), default);

        Assert.True(result.IsCreated);
        // Snapshot en la reserva: editar la regla después no cambia este cobro
        Assert.Equal(500, captured!.PlatformFeeCrc);
        Assert.Equal(14500, captured.PriceCrc);
        // El comprobante cubre precio + cargo
        Assert.Equal(15000, result.Value!.PaymentInfo!.AmountCrc);
        Assert.Equal(15000, result.Value.TotalCrc);
    }

    [Fact]
    public async Task Create_sin_cargo_fijo_no_suma_nada_al_total()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules { PaymentWindowMinutes = 60 });
        var slot = CreateSlot();
        _reservations.GetByIdempotencyKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _service.CreateAsync(
            Guid.NewGuid(), new CreateReservationRequest(slot.Id, "key-nofee", Subject: "Cálculo I"), default);

        Assert.True(result.IsCreated);
        Assert.Equal(0, result.Value!.PlatformFeeCrc);
        Assert.Equal(14500, result.Value.PaymentInfo!.AmountCrc);
        Assert.Equal(14500, result.Value.TotalCrc);
    }

    [Fact]
    public async Task Create_con_cargo_fijo_y_monedero_debita_precio_mas_cargo()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules { PlatformFeeCrc = 500 });
        var slot = CreateSlot();
        var studentId = Guid.NewGuid();

        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _reservations.GetActiveBySlotAsync(slot.Id, Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _reservations.GetByIdempotencyKeyAsync("key-fee-wallet", Arg.Any<CancellationToken>()).Returns((Reservation?)null);
        _wallet.TryDebitAsync(studentId, 15000, Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await _service.CreateAsync(
            studentId,
            new CreateReservationRequest(slot.Id, "key-fee-wallet", UseWalletBalance: true, Subject: "Cálculo I"),
            default);

        // El monedero paga el total con cargo; si solo tuviera 14500 caería a SINPE.
        Assert.True(result.IsCreated);
        Assert.Equal(ReservationStatus.Confirmed, result.Value!.Status);
        await _wallet.Received(1).TryDebitAsync(
            studentId, 15000, Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_confirmada_reembolsa_solo_el_precio_sin_el_cargo_fijo()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot(DateTime.UtcNow.AddDays(1).AddHours(10));
        var reservation = CreateReservation(slot.Id, studentId, ReservationStatus.Confirmed);
        reservation.PlatformFeeCrc = 500;

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _wallet.GetBalanceAsync(studentId, Arg.Any<CancellationToken>()).Returns(0);

        await _service.CancelAsync(reservation.Id, studentId, default);

        // El cargo de servicio no se devuelve: el crédito es el precio del tutor
        await _wallet.Received(1).AddAsync(
            Arg.Is<WalletEntry>(w => w.UserId == studentId && w.AmountCrc == 14500),
            Arg.Any<CancellationToken>());
    }

    // --- GetByStudent: devuelve reservas del estudiante ---

    [Fact]
    public async Task GetByStudent_devuelve_reservas_del_estudiante()
    {
        var studentId = Guid.NewGuid();
        var slot = CreateSlot();
        var reservaNueva = CreateReservation(slot.Id, studentId, ReservationStatus.PendingPayment);
        // Navs pobladas como lo hace EF en producción (Include Slot.Tutor / Student)
        reservaNueva.Slot = slot;
        reservaNueva.Student = new User
        {
            Id = studentId,
            Email = "smoke@test.dev",
            FullName = "Smoke Estudiante",
            Role = Role.Estudiante,
            PasswordHash = "x",
            CreatedAt = DateTime.UtcNow,
        };

        _reservations.GetByStudentAsync(studentId, Arg.Any<CancellationToken>()).Returns(new List<Reservation> { reservaNueva });

        var result = await _service.GetByStudentAsync(studentId, default);

        Assert.Single(result);
        Assert.All(result, r => Assert.Equal(_tutor.Id, r.TutorId)); // TutorId real, no el StudentId
        Assert.All(result, r => Assert.Equal("Smoke Estudiante", r.StudentName));
    }

    // --- Contacto del tutor: solo en sesiones pagadas ---

    private Reservation ReservationWithPhone(
        Guid studentId, ReservationStatus status)
    {
        var slot = CreateSlot();
        slot.Tutor.Phone = "88884321";

        var reservation = CreateReservation(slot.Id, studentId, status);
        reservation.Slot = slot;
        reservation.Student = new User
        {
            Id = studentId,
            Email = "smoke@test.dev",
            FullName = "Smoke Estudiante",
            Role = Role.Estudiante,
            PasswordHash = "x",
            CreatedAt = DateTime.UtcNow,
        };

        return reservation;
    }

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Completed)]
    public async Task GetByStudent_expone_el_telefono_del_tutor_si_la_sesion_esta_pagada(
        ReservationStatus status)
    {
        var studentId = Guid.NewGuid();
        var reservation = ReservationWithPhone(studentId, status);

        _reservations.GetByStudentAsync(studentId, Arg.Any<CancellationToken>())
            .Returns(new List<Reservation> { reservation });

        var result = await _service.GetByStudentAsync(studentId, default);

        Assert.Equal("88884321", Assert.Single(result).TutorPhone);
    }

    [Theory]
    [InlineData(ReservationStatus.PendingPayment)]
    [InlineData(ReservationStatus.Cancelled)]
    [InlineData(ReservationStatus.Expired)]
    public async Task GetByStudent_oculta_el_telefono_si_la_sesion_no_esta_pagada(
        ReservationStatus status)
    {
        var studentId = Guid.NewGuid();
        var reservation = ReservationWithPhone(studentId, status);

        _reservations.GetByStudentAsync(studentId, Arg.Any<CancellationToken>())
            .Returns(new List<Reservation> { reservation });

        var result = await _service.GetByStudentAsync(studentId, default);

        // El número no debe llegar al navegador de una reserva sin pagar.
        Assert.Null(Assert.Single(result).TutorPhone);
    }
}
