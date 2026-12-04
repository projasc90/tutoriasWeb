using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using AuraLearn.Domain.Enums;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Disponibilidad real de slots y comprobante de liquidación del tutor.
///
/// Los dos defectos que se blindan aquí:
/// <list type="bullet">
///   <item>El selector ofrecía horas ya reservadas (el 409 aparecía al enviar).</item>
///   <item>El comprobante de un giro era solo de Admin y no comprobaba propiedad.</item>
/// </list>
/// </summary>
public class SlotAvailabilityAndTutorProofTests
{
    private readonly ISlotRepository _slots = Substitute.For<ISlotRepository>();

    private static Slot MakeSlot(Guid tutorId, DateTime start) => new()
    {
        Id = Guid.NewGuid(),
        TutorId = tutorId,
        StartAt = start,
        EndAt = start.AddHours(1),
    };

    [Fact]
    public async Task GetBookable_descuenta_las_horas_con_reserva_activa()
    {
        var tutorId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var free = MakeSlot(tutorId, now.AddDays(1));
        var taken = MakeSlot(tutorId, now.AddDays(1).AddHours(1));

        _slots.EnsureAheadInRangeAsync(
                Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([free, taken]);
        _slots.GetUnavailableSlotIdsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([taken.Id]);

        var service = new SlotAvailabilityService(_slots);
        var result = await service.GetBookableAsync(
            [tutorId], now, now.AddDays(7), CancellationToken.None);

        Assert.Single(result);
        Assert.Equal(free.Id, result[0].Id);
    }

    [Fact]
    public async Task GetBookable_sin_reservas_devuelve_todas_las_horas()
    {
        var tutorId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var a = MakeSlot(tutorId, now.AddDays(1));
        var b = MakeSlot(tutorId, now.AddDays(1).AddHours(1));

        _slots.EnsureAheadInRangeAsync(
                Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([a, b]);
        _slots.GetUnavailableSlotIdsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var service = new SlotAvailabilityService(_slots);
        var result = await service.GetBookableAsync([tutorId], now, now.AddDays(7), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }

    // ── Comprobante de liquidación del tutor ─────────────────────

    private static TutorPayoutBatch Batch(Guid tutorUserId, string? proofPath = "path/proof.png") => new()
    {
        Id = Guid.NewGuid(),
        TutorId = Guid.NewGuid(),
        TutorUserId = tutorUserId,
        TotalCrc = 13050,
        ConfirmationNumber = "SINPE-1",
        AmountCrc = 13050,
        ComprobanteStoragePath = proofPath,
        ComprobanteFileName = "proof.png",
        ComprobanteContentType = "image/png",
        ComprobanteSizeBytes = 1024,
        CreatedByUserId = Guid.NewGuid(),
        CreatedAt = DateTime.UtcNow,
    };

    private static TutorPayoutService PayoutService(ITutorPayoutRepository repo) =>
        new(repo, Substitute.For<IWalletRepository>(), Substitute.For<IFileStorage>(),
            new CreateTutorPayoutValidator());

    [Fact]
    public async Task El_tutor_obtiene_su_propio_comprobante()
    {
        var tutorUserId = Guid.NewGuid();
        var batch = Batch(tutorUserId);

        var repo = Substitute.For<ITutorPayoutRepository>();
        repo.GetBatchAsync(batch.Id, Arg.Any<CancellationToken>())
            .Returns(new TutorPayoutBatchDetail(batch, "M.Sc. Tutor", []));

        var proof = await PayoutService(repo).GetComprobanteForUserAsync(
            batch.Id, tutorUserId, CancellationToken.None);

        Assert.NotNull(proof);
        Assert.Equal("path/proof.png", proof!.StoragePath);
        Assert.Equal("image/png", proof.ContentType);
    }

    [Fact]
    public async Task El_tutor_no_ve_el_comprobante_de_otro_tutor()
    {
        var batch = Batch(tutorUserId: Guid.NewGuid());

        var repo = Substitute.For<ITutorPayoutRepository>();
        repo.GetBatchAsync(batch.Id, Arg.Any<CancellationToken>())
            .Returns(new TutorPayoutBatchDetail(batch, "Otro Tutor", []));

        var proof = await PayoutService(repo).GetComprobanteForUserAsync(
            batch.Id, Guid.NewGuid(), CancellationToken.None); // solicitante ajeno

        Assert.Null(proof);
    }

    [Fact]
    public async Task Giro_sin_adjunto_devuelve_null()
    {
        var tutorUserId = Guid.NewGuid();
        var batch = Batch(tutorUserId, proofPath: null);

        var repo = Substitute.For<ITutorPayoutRepository>();
        repo.GetBatchAsync(batch.Id, Arg.Any<CancellationToken>())
            .Returns(new TutorPayoutBatchDetail(batch, "M.Sc. Tutor", []));

        var proof = await PayoutService(repo).GetComprobanteForUserAsync(
            batch.Id, tutorUserId, CancellationToken.None);

        Assert.Null(proof);
    }
}
