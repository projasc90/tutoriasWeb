using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Cálculo del neto al tutor: precio menos comisión de plataforma.
/// TDD del cambio «comisión configurable, default 10 %, sin recálculo retroactivo».
/// </summary>
public class TutorCommissionTests
{
    [Theory]
    // precio, comisión %, neto esperado
    [InlineData(10000, 0, 10000)]
    [InlineData(10000, 10, 9000)]
    [InlineData(14500, 10, 13050)]
    [InlineData(20000, 20, 16000)]
    [InlineData(9999, 10, 8999)] // 999.9 → 1000 de comisión (redondeo away from zero)
    [InlineData(10500, 15, 8925)]
    [InlineData(1000, 50, 500)]
    public void Neto_aplica_la_comision_y_redondea_al_colon(int price, int commission, int expected)
    {
        Assert.Equal(expected, ReservationService.CalculateNetPayout(price, commission));
    }

    [Fact]
    public void Comision_negativa_se_trata_como_cero()
    {
        Assert.Equal(10000, ReservationService.CalculateNetPayout(10000, -5));
    }

    [Fact]
    public void Comision_mayor_al_maximo_se_acota_a_50_por_ciento()
    {
        Assert.Equal(5000, ReservationService.CalculateNetPayout(10000, 90));
    }

    [Fact]
    public void Precio_cero_o_negativo_no_genera_liquidacion()
    {
        Assert.Equal(0, ReservationService.CalculateNetPayout(0, 10));
        Assert.Equal(0, ReservationService.CalculateNetPayout(-500, 10));
    }
}

/// <summary>
/// Reglas de la creación de un giro al tutor (ADR-019):
/// total desde el ledger, una sesión por giro, comprobante validado.
/// </summary>
public class TutorPayoutServiceTests
{
    private readonly ITutorPayoutRepository _payouts = Substitute.For<ITutorPayoutRepository>();
    private readonly IWalletRepository _wallet = Substitute.For<IWalletRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly TutorPayoutService _sut;

    private static readonly Guid TutorUserId = Guid.NewGuid();
    private static readonly Guid TutorId = Guid.NewGuid();

    public TutorPayoutServiceTests()
    {
        _sut = new TutorPayoutService(
            _payouts, _wallet, _storage, new CreateTutorPayoutValidator());
    }

    private static PendingPayoutRow Pending(Guid reservationId, int amount) => new(
        reservationId, Guid.NewGuid(), TutorId, TutorUserId, "M.Sc. Tutor",
        Guid.NewGuid(), "Ana Vargas", DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-2).AddHours(1),
        amount);

    private static CreateTutorPayoutRequest Request(params Guid[] ids) => new(
        ids,
        ConfirmationNumber: "SINPE-123456",
        AmountCrc: 10000,
        Phone: "88881234",
        Comprobante: new ComprobanteAttachmentRequest(
            $"{Guid.NewGuid():N}/comprobante/abc.png", "abc.png", "image/png", 1024),
        Notes: null);

    private void StubValidProof()
    {
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));
        _wallet.GetBalanceAsync(TutorUserId, Arg.Any<CancellationToken>()).Returns(50_000);
    }

    [Fact]
    public async Task Crea_el_giro_sumando_los_creditos_del_ledger()
    {
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>())
            .Returns([Pending(r1, 6000), Pending(r2, 4000)]);
        StubValidProof();

        var result = await _sut.CreateAsync(Request(r1, r2), Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.Equal(10000, result.Value!.TotalCrc);
        Assert.Equal(2, result.Value.SessionCount);
        await _payouts.Received(1).CreateBatchAsync(
            Arg.Is<Domain.Entities.TutorPayoutBatch>(b =>
                b.TotalCrc == 10000 && b.ConfirmationNumber == "SINPE-123456"),
            Arg.Is<IReadOnlyList<Domain.Entities.TutorPayoutItem>>(i => i.Count == 2),
            TutorUserId, 10000, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Monto_del_comprobante_distinto_al_calculado_devuelve_422_con_el_esperado()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>())
            .Returns([Pending(r1, 7800)]);
        StubValidProof();

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(TutorPayoutErrors.AmountMismatch, result.ErrorCode);
        Assert.Equal(7800, result.ExpectedAmountCrc);
        await _payouts.DidNotReceive().CreateBatchAsync(
            Arg.Any<Domain.Entities.TutorPayoutBatch>(),
            Arg.Any<IReadOnlyList<Domain.Entities.TutorPayoutItem>>(),
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sesion_ya_liquidada_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetAlreadySettledReservationIdsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([r1]);

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(TutorPayoutErrors.AlreadySettled, result.ErrorCode);
    }

    [Fact]
    public async Task Numero_de_confirmacion_reutilizado_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([Pending(r1, 10000)]);
        _payouts.ConfirmationExistsAsync("SINPE-123456", Arg.Any<CancellationToken>()).Returns(true);
        StubValidProof();

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.ConfirmationReused, result.ErrorCode);
    }

    [Fact]
    public async Task Sesiones_de_tutores_distintos_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        var r2 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([
            Pending(r1, 5000),
            new PendingPayoutRow(r2, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Otro Tutor",
                Guid.NewGuid(), "Luis", DateTime.UtcNow, DateTime.UtcNow, 5000),
        ]);
        StubValidProof();

        var result = await _sut.CreateAsync(Request(r1, r2), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.MixedTutors, result.ErrorCode);
    }

    [Fact]
    public async Task Comprobante_que_no_existe_en_el_storage_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([Pending(r1, 10000)]);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((StoredFileInfo?)null);

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.ProofInvalid, result.ErrorCode);
    }

    [Fact]
    public async Task Comprobante_con_tipo_no_permitido_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([Pending(r1, 10000)]);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "application/zip"));

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.ProofInvalid, result.ErrorCode);
    }

    [Fact]
    public async Task Saldo_insuficiente_del_tutor_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([Pending(r1, 10000)]);
        _storage.GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(1024, "image/png"));
        _wallet.GetBalanceAsync(TutorUserId, Arg.Any<CancellationToken>()).Returns(500);

        var result = await _sut.CreateAsync(Request(r1), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.InsufficientBalance, result.ErrorCode);
    }

    [Fact]
    public async Task Seleccion_vacia_devuelve_422()
    {
        var result = await _sut.CreateAsync(new CreateTutorPayoutRequest(
            [], "SINPE-1", 1000, null, null, null), Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Sin_comprobante_devuelve_422()
    {
        var r1 = Guid.NewGuid();
        _payouts.GetPendingAsync(null, null, Arg.Any<CancellationToken>()).Returns([Pending(r1, 10000)]);

        var result = await _sut.CreateAsync(new CreateTutorPayoutRequest(
            [r1], "SINPE-123456", 10000, null, null, null), Guid.NewGuid(), default);

        Assert.Equal(TutorPayoutErrors.ProofInvalid, result.ErrorCode);
    }
}
