using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Bloques de sesiones continuas (ADR-021): varias horas seguidas del mismo tutor
/// pagadas con un único comprobante SINPE.
///
/// Invariantes que se prueban aquí:
/// <list type="bullet">
///   <item>1..4 slots, mismo tutor y horas encadenadas (<c>EndAt[i] == StartAt[i+1]</c>).</item>
///   <item>Todo o nada: si una hora está tomada, no se persiste ninguna reserva.</item>
///   <item>Con monedero se paga el <b>total</b>, nunca una parte.</item>
///   <item>El comprobante se valida contra el total del bloque, no contra una sesión.</item>
/// </list>
/// </summary>
public class ReservationBlockTests
{
    private readonly IReservationRepository _reservations = Substitute.For<IReservationRepository>();
    private readonly ISlotRepository _slots = Substitute.For<ISlotRepository>();
    private readonly IWalletRepository _wallet = Substitute.For<IWalletRepository>();
    private readonly IBookingRulesRepository _bookingRules = Substitute.For<IBookingRulesRepository>();
    private readonly ReservationService _sut;

    private static readonly Guid TutorId = Guid.NewGuid();
    private static readonly Guid TutorUserId = Guid.NewGuid();

    private static readonly DateTime Base = DateTime.UtcNow.AddDays(3);

    public ReservationBlockTests()
    {
        _sut = new ReservationService(
            _reservations,
            _slots,
            _wallet,
            new SinpeConfig("88888888"),
            new SinpeComprobanteValidator(),
            _bookingRules,
            TestMeetCoordinator.Disabled(_reservations),
            Substitute.For<IFileStorage>(),
            TestSinpeAccounts.Empty());

        // Por defecto el guardado atómico funciona: el repositorio real ejecutaría el
        // delegado de cobro dentro de su transacción, así que el doble también lo hace.
        _reservations.TryAddBlockAsync(
                Arg.Any<IReadOnlyList<Reservation>>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<Func<CancellationToken, Task<bool>>?>())
            .Returns(async call =>
            {
                var afterInsert = call.ArgAt<Func<CancellationToken, Task<bool>>?>(2);
                if (afterInsert is not null)
                    await afterInsert(call.ArgAt<CancellationToken>(1));
                return true;
            });
    }

    /// <summary>Crea un tutor de prueba con su slot de una hora a partir de <paramref name="start"/>.</summary>
    private static (Tutor tutor, Slot slot) MakeSlot(DateTime start, Guid? tutorId = null, Guid? tutorUserId = null)
    {
        var tutor = new Tutor
        {
            Id = tutorId ?? TutorId,
            UserId = tutorUserId ?? TutorUserId,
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

        var slot = new Slot
        {
            Id = Guid.NewGuid(),
            TutorId = tutor.Id,
            StartAt = start,
            EndAt = start.AddHours(1),
            Tutor = tutor,
        };

        return (tutor, slot);
    }

    private void StubSlots(params Slot[] slots)
    {
        foreach (var slot in slots)
            _slots.GetByIdAsync(slot.Id, Arg.Any<CancellationToken>()).Returns(slot);
    }

    [Fact]
    public async Task Bloque_de_dos_horas_consecutivas_crea_dos_reservas_con_el_mismo_grupo()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1));
        StubSlots(s1, s2);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([s1.Id, s2.Id], "block-key-1", Subject: "Cálculo I"),
            default);

        Assert.True(result.IsCreated);
        Assert.Equal(2, result.Value!.Group!.SessionCount);
        Assert.Equal(29000, result.Value.Group.TotalCrc);

        await _reservations.Received(1).TryAddBlockAsync(
            Arg.Is<IReadOnlyList<Reservation>>(list =>
                list.Count == 2 &&
                list.All(r => r.BookingGroupId != null) &&
                list.Select(r => r.BookingGroupId).Distinct().Count() == 1 &&
                list.All(r => r.PriceCrc == 14500)),
            Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task Horas_no_consecutivas_devuelven_Invalid()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s3) = MakeSlot(Base.AddHours(2)); // hueco de una hora entre medio
        StubSlots(s1, s3);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(), new CreateBookingBlockRequest([s1.Id, s3.Id], "key", Subject: "Cálculo I"), default);

        Assert.True(result.IsInvalid);
        await _reservations.DidNotReceive().TryAddBlockAsync(
            Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task Slots_de_tutores_distintos_devuelven_Invalid()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1), tutorId: Guid.NewGuid(), tutorUserId: Guid.NewGuid());
        StubSlots(s1, s2);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(), new CreateBookingBlockRequest([s1.Id, s2.Id], "key", Subject: "Cálculo I"), default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Mas_de_cuatro_sesiones_devuelve_Invalid()
    {
        var slots = Enumerable.Range(0, 5)
            .Select(i => MakeSlot(Base.AddHours(i)).slot)
            .ToArray();
        StubSlots(slots);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest(slots.Select(s => s.Id).ToList(), "key"),
            default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Hora_ya_reservada_devuelve_Conflict()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1));
        StubSlots(s1, s2);

        _reservations.GetActiveBySlotAsync(s2.Id, Arg.Any<CancellationToken>())
            .Returns(new Reservation
            {
                Id = Guid.NewGuid(),
                SlotId = s2.Id,
                StudentId = Guid.NewGuid(),
                Status = ReservationStatus.Confirmed,
                PriceCrc = 14500,
                IdempotencyKey = "otro",
                ExpiresAt = DateTime.UtcNow.AddMinutes(60),
                CreatedAt = DateTime.UtcNow,
            });

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(), new CreateBookingBlockRequest([s1.Id, s2.Id], "key", Subject: "Cálculo I"), default);

        Assert.True(result.IsConflict);
        await _reservations.DidNotReceive().TryAddBlockAsync(
            Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task Colision_al_guardar_no_persiste_ninguna_ni_cobra_al_estudiante()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1));
        StubSlots(s1, s2);

        var studentId = Guid.NewGuid();

        // Otra reserva ganó una de las horas entre la validación y el guardado: el
        // repositorio revierte la transacción entera, así que el delegado de cobro
        // nunca llega a ejecutarse (antes se cobraba y luego se compensaba).
        _reservations.TryAddBlockAsync(
                Arg.Any<IReadOnlyList<Reservation>>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<Func<CancellationToken, Task<bool>>?>())
            .Returns(false);

        var result = await _sut.CreateBlockAsync(
            studentId,
            new CreateBookingBlockRequest([s1.Id, s2.Id], "key", UseWalletBalance: true, Subject: "Cálculo I"),
            default);

        Assert.True(result.IsConflict);

        await _wallet.DidNotReceive().TryDebitInCurrentTransactionAsync(
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
        await _wallet.DidNotReceive().AddAsync(Arg.Any<WalletEntry>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Pago_con_monedero_debita_el_total_del_bloque()
    {
        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1));
        StubSlots(s1, s2);

        var studentId = Guid.NewGuid();
        _wallet.TryDebitInCurrentTransactionAsync(
                studentId, 29000, Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(true);

        var result = await _sut.CreateBlockAsync(
            studentId,
            new CreateBookingBlockRequest([s1.Id, s2.Id], "key", UseWalletBalance: true, Subject: "Cálculo I"),
            default);

        Assert.True(result.IsCreated);
        Assert.Equal(ReservationStatus.Confirmed, result.Value!.Status);

        // Un solo débito por el total, nunca uno por sesión, y ya con la reserva
        // insertada (la FK a reservations es Restrict).
        await _wallet.Received(1).TryDebitInCurrentTransactionAsync(
            studentId, 29000, Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reintento_con_la_misma_clave_devuelve_el_bloque_existente()
    {
        var (tutor, s1) = MakeSlot(Base);
        var existing = new Reservation
        {
            Id = Guid.NewGuid(),
            SlotId = s1.Id,
            StudentId = Guid.NewGuid(),
            Status = ReservationStatus.PendingPayment,
            PriceCrc = 14500,
            IdempotencyKey = "key-replay",
            BookingGroupId = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            CreatedAt = DateTime.UtcNow,
            Slot = new Slot { Id = s1.Id, TutorId = tutor.Id, StartAt = s1.StartAt, EndAt = s1.EndAt, Tutor = tutor },
        };

        _reservations.GetByBookingGroupKeyAsync("key-replay", Arg.Any<CancellationToken>())
            .Returns(existing);

        var result = await _sut.CreateBlockAsync(
            existing.StudentId, new CreateBookingBlockRequest([s1.Id], "key-replay", Subject: "Cálculo I"), default);

        Assert.True(result.IsFound);
        Assert.False(result.IsCreated);
        await _reservations.DidNotReceive().TryAddBlockAsync(
            Arg.Any<IReadOnlyList<Reservation>>(), Arg.Any<CancellationToken>(),
            Arg.Any<Func<CancellationToken, Task<bool>>?>());
    }

    [Fact]
    public async Task Una_sola_hora_es_un_bloque_valido_de_una_sesion()
    {
        var (_, s1) = MakeSlot(Base);
        StubSlots(s1);

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(), new CreateBookingBlockRequest([s1.Id], "key-one", Subject: "Cálculo I"), default);

        Assert.True(result.IsCreated);
        Assert.Equal(1, result.Value!.Group!.SessionCount);
        Assert.Equal(14500, result.Value.Group.TotalCrc);
    }

    [Fact]
    public async Task El_cargo_fijo_se_cobra_una_sola_vez_por_bloque()
    {
        _bookingRules.GetAsync(Arg.Any<CancellationToken>()).Returns(new BookingRules
        {
            PlatformFeeCrc = 500,
            PlatformFeeDescription = "Comisión de servicio",
        });

        var (_, s1) = MakeSlot(Base);
        var (_, s2) = MakeSlot(Base.AddHours(1));
        StubSlots(s1, s2);

        IReadOnlyList<Reservation>? persisted = null;
        _reservations.TryAddBlockAsync(
                Arg.Any<IReadOnlyList<Reservation>>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<Func<CancellationToken, Task<bool>>?>())
            .Returns(call =>
            {
                persisted = call.ArgAt<IReadOnlyList<Reservation>>(0);
                return Task.FromResult(true);
            });

        var result = await _sut.CreateBlockAsync(
            Guid.NewGuid(),
            new CreateBookingBlockRequest([s1.Id, s2.Id], "key-fee", Subject: "Cálculo I"),
            default);

        Assert.True(result.IsCreated);
        // El cargo va solo en la primera reserva del grupo: sumar filas nunca lo duplica
        Assert.Equal(500, persisted![0].PlatformFeeCrc);
        Assert.Equal(0, persisted[1].PlatformFeeCrc);
        // El total del comprobante es 2 × 14500 + 500
        Assert.Equal(29500, result.Value!.PaymentInfo!.AmountCrc);
        Assert.Equal(29500, result.Value.Group!.TotalCrc);
        Assert.Equal(500, result.Value.Group.PlatformFeeCrc);
        Assert.Equal(29000, result.Value.Group.SubtotalCrc);
    }
}
