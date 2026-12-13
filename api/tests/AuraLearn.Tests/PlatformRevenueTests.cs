using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Informe de ingresos de la plataforma: cargos fijos cobrados al estudiante y
/// comisiones porcentuales retenidas al tutor.
///
/// El servicio no calcula montos (los lee ya congelados), así que lo que se prueba
/// aquí es la agregación: totales por origen, serie mensual en hora de Costa Rica,
/// agrupación por tutor, paginación y rangos inválidos.
/// </summary>
public class PlatformRevenueTests
{
    private readonly IPlatformRevenueRepository _repository = Substitute.For<IPlatformRevenueRepository>();
    private readonly PlatformRevenueService _service;

    private static readonly Guid TutorA = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
    private static readonly Guid TutorB = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3302");

    public PlatformRevenueTests()
    {
        _service = new PlatformRevenueService(_repository);
    }

    private static PlatformRevenueRow Fee(int amount, DateTime at, Guid? tutor = null, int price = 14500) =>
        new(Guid.NewGuid(), tutor ?? TutorA, "Dr. Carlos Solano", "Estudiante Uno", at, price, amount);

    private static PlatformRevenueRow Commission(int amount, DateTime at, Guid? tutor = null, int price = 14500) =>
        new(Guid.NewGuid(), tutor ?? TutorA, "Dr. Carlos Solano", "Estudiante Uno", at, price, amount);

    private void Stub(
        IReadOnlyList<PlatformRevenueRow>? fees = null,
        IReadOnlyList<PlatformRevenueRow>? commissions = null)
    {
        _repository.GetFeeIncomeAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(fees ?? []);
        _repository.GetCommissionIncomeAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(commissions ?? []);
    }

    private Task<PlatformRevenueResult> Query(
        DateOnly? from = null, DateOnly? to = null, int page = 1, int pageSize = 25) =>
        _service.GetAsync(from, to, page, pageSize, default);

    [Fact]
    public async Task Suma_cargos_y_comisiones_por_separado()
    {
        Stub(
            fees: [Fee(500, new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc))],
            commissions: [Commission(1450, new DateTime(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc))]);

        var result = await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12));

        Assert.False(result.IsInvalid);
        var dto = result.Value!;
        Assert.Equal(500, dto.FeeRevenueCrc);
        Assert.Equal(1450, dto.CommissionRevenueCrc);
        Assert.Equal(1950, dto.TotalRevenueCrc);
        Assert.Equal(2, dto.TotalCount);
        // Dos reservas distintas, cada una con su precio
        Assert.Equal(29000, dto.TutorSalesCrc);
    }

    [Fact]
    public async Task Una_reserva_con_cargo_y_comision_cuenta_una_sola_vez_en_las_ventas()
    {
        var reservationId = Guid.NewGuid();
        var at = new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc);
        Stub(
            fees: [new PlatformRevenueRow(reservationId, TutorA, "Dr. Carlos Solano", "Estudiante Uno", at, 14500, 500)],
            commissions: [new PlatformRevenueRow(reservationId, TutorA, "Dr. Carlos Solano", "Estudiante Uno", at, 14500, 1450)]);

        var result = await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12));

        Assert.Equal(14500, result.Value!.TutorSalesCrc);
    }

    [Fact]
    public async Task Agrupa_por_mes_en_hora_de_Costa_Rica()
    {
        // 1 de diciembre 03:00 UTC = 30 de noviembre 21:00 en Costa Rica
        Stub(fees: [Fee(500, new DateTime(2026, 12, 1, 3, 0, 0, DateTimeKind.Utc))]);

        var result = await Query(new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 12));

        var month = Assert.Single(result.Value!.Months);
        Assert.Equal("2026-11", month.Month);
        Assert.Equal(500, month.FeeCrc);
    }

    [Fact]
    public async Task Agrupa_por_tutor_del_mayor_al_menor_ingreso()
    {
        Stub(
            fees:
            [
                Fee(500, new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc), TutorA),
                Fee(200, new DateTime(2026, 12, 10, 16, 0, 0, DateTimeKind.Utc), TutorB),
            ],
            commissions: [Commission(1450, new DateTime(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc), TutorA)]);

        var result = await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12));

        var tutors = result.Value!.Tutors;
        Assert.Equal(2, tutors.Count);
        Assert.Equal(TutorA, tutors[0].TutorId);
        Assert.Equal(1950, tutors[0].TotalCrc);
        Assert.Equal(2, tutors[0].MovementCount);
        Assert.Equal(200, tutors[1].TotalCrc);
    }

    [Fact]
    public async Task Pagina_los_movimientos_del_mas_reciente_al_mas_antiguo()
    {
        var day = 1;
        Stub(fees: Enumerable.Range(0, 3)
            .Select(_ => Fee(100, new DateTime(2026, 12, day++, 15, 0, 0, DateTimeKind.Utc)))
            .ToList());

        var result = await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12), page: 2, pageSize: 2);

        var dto = result.Value!;
        Assert.Equal(3, dto.TotalCount);
        Assert.Equal(2, dto.Page);
        // Última página con 1 movimiento: el más antiguo (día 1)
        var item = Assert.Single(dto.Items);
        Assert.Equal(new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc), item.OccurredAt);
    }

    [Fact]
    public async Task Ignora_movimientos_de_monto_cero()
    {
        Stub(commissions: [Commission(0, new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc))]);

        var result = await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12));

        Assert.Equal(0, result.Value!.TotalCount);
        Assert.Empty(result.Value.Items);
    }

    [Fact]
    public async Task Rango_invertido_devuelve_invalid()
    {
        var result = await Query(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 1));

        Assert.True(result.IsInvalid);
        Assert.Equal(PlatformRevenueErrors.InvalidRange, result.ErrorCode);
    }

    [Fact]
    public async Task Rango_mayor_a_tres_anios_devuelve_invalid()
    {
        var result = await Query(new DateOnly(2022, 1, 1), new DateOnly(2026, 12, 12));

        Assert.True(result.IsInvalid);
        Assert.Equal(PlatformRevenueErrors.InvalidRange, result.ErrorCode);
    }

    [Fact]
    public void ResolveRange_sin_fechas_devuelve_los_ultimos_seis_meses()
    {
        var (from, to) = PlatformRevenueService.ResolveRange(
            null, null, new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateOnly(2026, 12, 12), to);
        Assert.Equal(new DateOnly(2026, 7, 1), from);
    }

    [Fact]
    public async Task La_ventana_de_consulta_usa_medianoche_de_Costa_Rica()
    {
        DateTime? capturedFrom = null;
        DateTime? capturedTo = null;
        _repository.GetFeeIncomeAsync(
                Arg.Do<DateTime>(value => capturedFrom = value),
                Arg.Do<DateTime>(value => capturedTo = value),
                Arg.Any<CancellationToken>())
            .Returns([]);
        _repository.GetCommissionIncomeAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([]);

        await Query(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 12));

        // Medianoche CR = 06:00 UTC; el 13 de diciembre a las 00:00 CR cierra la ventana
        Assert.Equal(new DateTime(2026, 12, 1, 6, 0, 0, DateTimeKind.Utc), capturedFrom);
        Assert.Equal(new DateTime(2026, 12, 13, 6, 0, 0, DateTimeKind.Utc), capturedTo);
    }
}
