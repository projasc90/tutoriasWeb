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
            _storage);

        _reservations.TryAddRangeAsync(Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>())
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
            Institution = "UCR",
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
        await _reservations.DidNotReceive().TryAddRangeAsync(
            Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>());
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
        await _reservations.Received(1).TryAddRangeAsync(
            Arg.Is<IReadOnlyList<Reservation>>(list =>
                list.Count == 2 && list.All(r => r.Subject == "Cálculo I")),
            Arg.Any<CancellationToken>());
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

    private static Reservation PendingReservation(Guid studentId, Guid slotId, Guid? groupId = null) => new()
    {
        Id = Guid.NewGuid(),
        SlotId = slotId,
        StudentId = studentId,
        Status = ReservationStatus.PendingPayment,
        PriceCrc = 14500,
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
