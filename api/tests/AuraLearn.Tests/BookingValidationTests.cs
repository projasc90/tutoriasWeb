using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Endurecimiento del bloque de reservas tras el incidente en producción:
///
/// <list type="bullet">
///   <item><b>22001 value too long</b>: la clave de idempotencia compuesta con los
///   ids de los slots superaba el <c>varchar(100)</c> de la columna. Ahora se valida
///   en el servicio y el límite vive en <see cref="BookingBlockLimits"/>.</item>
///   <item><b>Materia obligatoria</b>: debe existir y pertenecer al tutor; viaja en
///   la reserva para que el tutor sepa qué preparar.</item>
///   <item><b>Comprobante adjunto</b>: el archivo es obligatorio y su ruta debe
///   colgar del estudiante (nadie adopta el comprobante de otro).</item>
/// </list>
/// </summary>
public class BookingValidationTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly ISlotRepository _slots = Substitute.For<ISlotRepository>();
    private readonly IWalletRepository _wallet = Substitute.For<IWalletRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ReservationService _sut;

    private static readonly DateTime Base = DateTime.UtcNow.AddDays(3);
    private static readonly Guid TutorUserId = Guid.NewGuid();

    public BookingValidationTests()
    {
        _sut = new ReservationService(
            _reservations,
            _slots,
            _wallet,
            new SinpeConfig("88888888"),
            new SinpeComprobanteValidator(),
            Substitute.For<IBookingRulesRepository>(),
            TestMeetCoordinator.Disabled(_reservations),
            _storage,
            TestSinpeAccounts.Empty());

        _reservations.TryAddBlockAsync(Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>(), Arg.Any<Func<CancellationToken, Task<bool>>?>())
            .Returns(true);
    }

    private static Slot MakeSlot(DateTime start, string[]? subjects = null)
    {
        var tutor = new Tutor
        {
            Id = Guid.NewGuid(),
            UserId = TutorUserId,
            Name = "M.Sc. Tutor",
            Credentials = "M.Sc.",
            Institutions = ["UCR"],
            Bio = "Bio de prueba suficientemente larga.",
            Subjects = (subjects ?? ["Cálculo I"]).ToList(),
            PriceCrc = 14500,
            PriceUsd = 25,
            VerificationStatus = VerificationStatus.Verified,
            CreatedAt = DateTime.UtcNow,
        };

        return new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            StartAt = start,
            EndAt = start.AddHours(1),
            Tutor = tutor,
        };
    }

    // ── Idempotencia ────────────────────────────────────────────

    [Fact]
    public async Task Clave_mas_larga_que_la_columna_devuelve_Invalid_y_no_llega_a_la_BD()
    {
        var slot = MakeSlot(Base);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        // La clave que rompía producción: 2 slots concatenados = 138 caracteres.
        var tooLong = new string('x', BookingBlockLimits.MaxIdempotencyKeyLength + 1);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], tooLong, Subject: "Cálculo I"),
            default);

        Assert.True(result.IsInvalid);
        await _reservations.DidNotReceive().TryAddBlockAsync(
            Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task Clave_vacia_devuelve_Invalid()
    {
        var slot = MakeSlot(Base);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], "   ", Subject: "Cálculo I"),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Clave_del_largo_maximo_es_valida()
    {
        var slot = MakeSlot(Base);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var key = new string('k', BookingBlockLimits.MaxIdempotencyKeyLength);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], key, Subject: "Cálculo I"),
            default);

        Assert.True(result.IsCreated);
    }

    // ── Materia ─────────────────────────────────────────────────

    [Fact]
    public async Task Sin_materia_devuelve_Invalid()
    {
        var slot = MakeSlot(Base);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], "key"),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Materia_que_no_imparte_el_tutor_devuelve_Invalid()
    {
        var slot = MakeSlot(Base, ["Física I"]);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], "key", Subject: "Cálculo I"),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Materia_valida_se_persiste_en_todas_las_reservas_del_bloque()
    {
        // Dos horas consecutivas del MISMO tutor: se reutiliza el tutor del
        // primer slot (MakeSlot genera un tutor nuevo por llamada).
        var s1 = MakeSlot(Base);
        var s2 = MakeSlot(Base.AddHours(1));
        s2.TutorId = s1.TutorId;
        s2.Tutor = s1.Tutor;

        _slots.GetByIdAsync(s1.Id, Arg.Any<CancellationToken>()).Returns(s1);
        _slots.GetByIdAsync(s2.Id, Arg.Any<CancellationToken>()).Returns(s2);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([s1.Id, s2.Id], "key", Subject: "Cálculo I"),
            default);

        Assert.True(result.IsCreated);
        await _reservations.Received(1).TryAddBlockAsync(
            Arg.Is<IReadOnlyList<Reservation>>(list =>
                list.Count == 2 && list.All(r => r.Subject == "Cálculo I")),
            Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task La_materia_se_compara_sin_distinguir_mayusculas()
    {
        var slot = MakeSlot(Base, ["Cálculo I"]);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([slot.Id], "key", Subject: "cálculo i"),
            default);

        Assert.True(result.IsCreated);
    }

    // ── Comprobante del estudiante ──────────────────────────────

    private static Reservation PendingReservation(
        Guid studentId, Guid slotId, Guid? groupId = null, int platformFeeCrc = 0) => new()
    {
        Id = Guid.NewGuid(),
        SlotId = slotId,
        StudentId = studentId,
        Status = ReservationStatus.PendingPayment,
        PriceCrc = 14500,
        PlatformFeeCrc = platformFeeCrc,
        IdempotencyKey = "res-key",
        BookingGroupId = groupId,
        ExpiresAt = DateTime.UtcNow.AddMinutes(60),
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task Comprobante_sin_archivo_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest("202612040001", 14500, "88880000"),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Comprobante_con_ruta_de_otro_usuario_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);

        // Archivo válido en el storage, pero colgado de OTRO id de usuario.
        var otherUser = Guid.NewGuid();
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                "202612040001", 14500, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{otherUser:N}/comprobante/abc.png", "abc.png", "image/png", 1024)),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Comprobante_valido_del_propio_estudiante_se_acepta()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                "202612040001", 14500, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{studentId:N}/comprobante/abc.png", "abc.png", "image/png", 1024)),
            default);

        Assert.True(result.IsFound);
        Assert.Equal($"{studentId:N}/comprobante/abc.png", reservation.ComprobanteStoragePath);
        Assert.Equal("image/png", reservation.ComprobanteContentType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Comprobante_sin_numero_de_referencia_se_acepta_y_no_consulta_unicidad(string? conf)
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                conf, 14500, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{studentId:N}/comprobante/sinnumero.png", "sinnumero.png", "image/png", 1024)),
            default);

        Assert.True(result.IsFound);
        Assert.Null(reservation.ConfirmationNumber);
        await _reservations.DidNotReceive()
            .GetByConfirmationNumberAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Comprobante_con_el_total_incluyendo_el_cargo_fijo_se_acepta()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id, platformFeeCrc: 500);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                "202612040001", 15000, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{studentId:N}/comprobante/fee.png", "fee.png", "image/png", 1024)),
            default);

        // 14500 de la sesión + 500 de cargo fijo: es el monto que el estudiante
        // transfirió y el que el Admin debe encontrar en el comprobante.
        Assert.True(result.IsFound);
        Assert.Equal(15000, reservation.ComprobanteAmountCrc);
    }

    [Fact]
    public async Task Comprobante_sin_el_cargo_fijo_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id, platformFeeCrc: 500);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        // Transferir solo el precio del tutor deja el cargo sin cubrir.
        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                "202612040002", 14500, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{studentId:N}/comprobante/nofee.png", "nofee.png", "image/png", 1024)),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Comprobante_que_no_existe_en_el_storage_devuelve_Invalid()
    {
        var studentId = Guid.NewGuid();
        var slot = MakeSlot(Base);
        var reservation = PendingReservation(studentId, slot.Id);

        _reservations.GetByIdAsync(reservation.Id, Arg.Any<CancellationToken>()).Returns(reservation);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((StoredFileInfo?)null);

        var result = await _sut.SubmitComprobanteAsync(
            reservation.Id,
            new SubmitComprobanteRequest(
                "202612040001", 14500, "88880000",
                new ComprobanteAttachmentRequest(
                    $"{studentId:N}/comprobante/nope.png", "nope.png", "image/png", 1024)),
            default);

        Assert.True(result.IsInvalid);
    }
}

/// <summary>
/// Regresión del 500 en `POST /api/reservations/{id}/comprobante` (2026-12-04).
///
/// Causa: el índice único `ux_reservations_group_confirmation` sobre
/// `booking_group_id` impedía que dos reservas del MISMO bloque tuvieran el mismo
/// número de comprobante — exactamente lo que hace el flujo, porque un bloque es
/// un solo pago. La primera fila lo ocupaba y la segunda violaba el índice.
/// </summary>
public class BookingGroupProofRegressionTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly ISlotRepository _slots = Substitute.For<ISlotRepository>();
    private readonly IWalletRepository _wallet = Substitute.For<IWalletRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ReservationService _sut;

    private static readonly DateTime Base = DateTime.UtcNow.AddDays(3);

    public BookingGroupProofRegressionTests()
    {
        _sut = new ReservationService(
            _reservations,
            _slots,
            _wallet,
            new SinpeConfig("88888888"),
            new SinpeComprobanteValidator(),
            Substitute.For<IBookingRulesRepository>(),
            TestMeetCoordinator.Disabled(_reservations),
            _storage,
            TestSinpeAccounts.Empty());
    }

    private static Tutor MakeTutor() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Name = "M.Sc. Tutor",
        Credentials = "M.Sc.",
        Institutions = ["UCR"],
        Bio = "Bio de prueba suficientemente larga.",
        Subjects = ["Cálculo I"],
        PriceCrc = 14500,
        PriceUsd = 25,
        VerificationStatus = VerificationStatus.Verified,
        CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task El_bloque_puede_escribir_el_mismo_comprobante_en_todas_sus_reservas()
    {
        var studentId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var tutor = MakeTutor();

        var s1 = new Slot { Id = Guid.NewGuid(), TutorId = tutor.Id, StartAt = Base, EndAt = Base.AddHours(1), Tutor = tutor };
        var s2 = new Slot { Id = Guid.NewGuid(), TutorId = tutor.Id, StartAt = Base.AddHours(1), EndAt = Base.AddHours(2), Tutor = tutor };

        var r1 = new Reservation
        {
            Id = Guid.NewGuid(), SlotId = s1.Id, StudentId = studentId,
            Status = ReservationStatus.PendingPayment, PriceCrc = 14500,
            IdempotencyKey = "k1", BookingGroupId = groupId,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60), CreatedAt = DateTime.UtcNow,
            Slot = s1,
        };
        var r2 = new Reservation
        {
            Id = Guid.NewGuid(), SlotId = s2.Id, StudentId = studentId,
            Status = ReservationStatus.PendingPayment, PriceCrc = 14500,
            IdempotencyKey = "k2", BookingGroupId = groupId,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60), CreatedAt = DateTime.UtcNow,
            Slot = s2,
        };

        _reservations.GetByIdAsync(r1.Id, Arg.Any<CancellationToken>()).Returns(r1);
        _reservations.GetByBookingGroupAsync(groupId, Arg.Any<CancellationToken>())
            .Returns([r1, r2]);
        _slots.GetByIdAsync(s1.Id, Arg.Any<CancellationToken>()).Returns(s1);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        // La BD acepta escribir el número en las dos filas del grupo.
        _reservations.MutateGroupAsync(groupId, Arg.Any<Action<IReadOnlyList<Reservation>>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var mutate = call.Arg<Action<IReadOnlyList<Reservation>>>();
                IReadOnlyList<Reservation> group = new[] { r1, r2 };
                mutate(group);
                return group;
            });

        var result = await _sut.SubmitComprobanteAsync(
            r1.Id,
            new SubmitComprobanteRequest(
                "202612049999", 29000, "88880000",
                new ComprobanteAttachmentRequest($"{studentId:N}/comprobante/x.png", "x.png", "image/png", 1024)),
            default);

        Assert.True(result.IsFound);
        // El mismo número queda en TODAS las sesiones del bloque (un solo pago).
        Assert.Equal("202612049999", r1.ConfirmationNumber);
        Assert.Equal("202612049999", r2.ConfirmationNumber);
    }

    [Fact]
    public async Task Reenviar_el_comprobante_del_mismo_bloque_no_se_confunde_con_otro_pago()
    {
        var studentId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var tutor = MakeTutor();
        var slot = new Slot { Id = Guid.NewGuid(), TutorId = tutor.Id, StartAt = Base, EndAt = Base.AddHours(1), Tutor = tutor };

        var mine = new Reservation
        {
            Id = Guid.NewGuid(), SlotId = slot.Id, StudentId = studentId,
            Status = ReservationStatus.PendingPayment, PriceCrc = 14500,
            IdempotencyKey = "k", BookingGroupId = groupId,
            ConfirmationNumber = "202612049999", // ya escrito por el propio bloque
            ExpiresAt = DateTime.UtcNow.AddMinutes(60), CreatedAt = DateTime.UtcNow,
            Slot = slot,
        };

        _reservations.GetByIdAsync(mine.Id, Arg.Any<CancellationToken>()).Returns(mine);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        // El número aparece en OTRA reserva, pero del mismo grupo.
        _reservations.GetByConfirmationNumberAsync("202612049999", Arg.Any<CancellationToken>())
            .Returns(new Reservation { Id = Guid.NewGuid(), BookingGroupId = groupId });
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));

        _reservations.MutateGroupAsync(groupId, Arg.Any<Action<IReadOnlyList<Reservation>>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var mutate = call.Arg<Action<IReadOnlyList<Reservation>>>();
                IReadOnlyList<Reservation> group = new[] { mine };
                mutate(group);
                return group;
            });

        var result = await _sut.SubmitComprobanteAsync(
            mine.Id,
            new SubmitComprobanteRequest(
                "202612049999", 14500, "88880000",
                new ComprobanteAttachmentRequest($"{studentId:N}/comprobante/x.png", "x.png", "image/png", 1024)),
            default);

        // Reenviar dentro del mismo bloque es legítimo: NO debe dar 409.
        Assert.True(result.IsFound);
    }

    [Fact]
    public async Task Un_comprobante_de_otro_pago_si_se_rechaza()
    {
        var studentId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var tutor = MakeTutor();
        var slot = new Slot { Id = Guid.NewGuid(), TutorId = tutor.Id, StartAt = Base, EndAt = Base.AddHours(1), Tutor = tutor };

        var mine = new Reservation
        {
            Id = Guid.NewGuid(), SlotId = slot.Id, StudentId = studentId,
            Status = ReservationStatus.PendingPayment, PriceCrc = 14500,
            IdempotencyKey = "k", BookingGroupId = groupId,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60), CreatedAt = DateTime.UtcNow,
            Slot = slot,
        };

        _reservations.GetByIdAsync(mine.Id, Arg.Any<CancellationToken>()).Returns(mine);
        _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
        // El número pertenece a un pago DISTINTO (otro grupo, o una reserva suelta).
        _reservations.GetByConfirmationNumberAsync("202612049999", Arg.Any<CancellationToken>())
            .Returns(new Reservation { Id = Guid.NewGuid(), BookingGroupId = Guid.NewGuid() });

        var result = await _sut.SubmitComprobanteAsync(
            mine.Id,
            new SubmitComprobanteRequest(
                "202612049999", 14500, "88880000",
                new ComprobanteAttachmentRequest($"{studentId:N}/comprobante/x.png", "x.png", "image/png", 1024)),
            default);

        Assert.True(result.IsConflict);
    }
}
