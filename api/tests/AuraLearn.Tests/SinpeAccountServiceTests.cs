using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests de la cuenta SINPE editable por el Admin (GET /api/sinpe-account,
/// PUT /api/admin/sinpe-account) y del codec de la metodología del perfil.
/// </summary>
public class SinpeAccountServiceTests
{
    private readonly ISinpeAccountRepository _repository = Substitute.For<ISinpeAccountRepository>();
    private readonly SinpeAccountService _service;

    public SinpeAccountServiceTests()
    {
        _service = new SinpeAccountService(
            _repository,
            new SinpeConfig("88776655"),
            new UpdateSinpeAccountValidator());
    }

    [Fact]
    public async Task Get_sin_fila_usa_el_numero_de_arranque_y_los_defaults()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<SinpeAccount?>(null));

        var dto = await _service.GetAsync(CancellationToken.None);

        // El fail-fast de arranque sigue siendo la red de seguridad del número.
        Assert.Equal("88776655", dto.ReceptorPhone);
        Assert.Equal(SinpeAccountDefaults.ReceptorName, dto.ReceptorName);
        Assert.Equal(SinpeAccountDefaults.PaymentReason, dto.PaymentReason);
    }

    [Fact]
    public async Task Get_con_fila_devuelve_los_valores_persistidos()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<SinpeAccount?>(new SinpeAccount
            {
                ReceptorPhone = "60123456",
                ReceptorName = "Academia TutHoras",
                PaymentReason = "TUTORIA-2026",
                UpdatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            }));

        var dto = await _service.GetAsync(CancellationToken.None);

        Assert.Equal("60123456", dto.ReceptorPhone);
        Assert.Equal("Academia TutHoras", dto.ReceptorName);
        Assert.Equal("TUTORIA-2026", dto.PaymentReason);
    }

    [Fact]
    public async Task Update_con_valores_validos_persiste_y_audita()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<SinpeAccount?>(new SinpeAccount()));
        var adminId = Guid.NewGuid();

        var result = await _service.UpdateAsync(
            new UpdateSinpeAccountRequest(" 60123456 ", " Academia TutHoras ", " TUTORIA-2026 "),
            adminId,
            CancellationToken.None);

        Assert.False(result.IsInvalid);
        Assert.Equal("60123456", result.Value!.ReceptorPhone);
        Assert.Equal("Academia TutHoras", result.Value!.ReceptorName);
        await _repository.Received(1).UpsertAsync(
            Arg.Is<SinpeAccount>(a =>
                a.ReceptorPhone == "60123456" &&
                a.ReceptorName == "Academia TutHoras" &&
                a.PaymentReason == "TUTORIA-2026" &&
                a.UpdatedByUserId == adminId),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("1234567", SinpeAccountErrors.InvalidPhone)]   // 7 dígitos
    [InlineData("123456789", SinpeAccountErrors.InvalidPhone)] // 9 dígitos
    [InlineData("1234abcd", SinpeAccountErrors.InvalidPhone)]  // no numérico
    [InlineData("", SinpeAccountErrors.InvalidPhone)]
    public async Task Update_con_telefono_invalido_devuelve_invalid(string phone, string expectedCode)
    {
        var result = await _service.UpdateAsync(
            new UpdateSinpeAccountRequest(phone, "Academia TutHoras", "TUTORIA-2026"),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(expectedCode, result.ErrorCode);
        await _repository.DidNotReceive().UpsertAsync(Arg.Any<SinpeAccount>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_con_motivo_demasiado_largo_devuelve_invalid()
    {
        var result = await _service.UpdateAsync(
            new UpdateSinpeAccountRequest("60123456", "Academia TutHoras", new string('X', 41)),
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.True(result.IsInvalid);
        Assert.Equal(SinpeAccountErrors.InvalidReason, result.ErrorCode);
    }
}

/// <summary>
/// El codec serializa los pasos como «Título|Descripción» en `text[]`; debe ser
/// tolerante a datos viejos o escritos a mano.
/// </summary>
public class ApproachItemsCodecTests
{
    [Fact]
    public void Encode_descarta_items_sin_titulo_y_recorta_espacios()
    {
        var encoded = ApproachItemsCodec.Encode(
        [
            new TutorApproachItemDto("  Diagnóstico  ", "  Ubico vacíos.  "),
            new TutorApproachItemDto("   ", "sin título"),
        ]);

        Assert.Single(encoded);
        Assert.Equal("Diagnóstico|Ubico vacíos.", encoded[0]);
    }

    [Fact]
    public void Encode_limita_a_tres_items()
    {
        var encoded = ApproachItemsCodec.Encode(
        [
            new TutorApproachItemDto("A", "1"),
            new TutorApproachItemDto("B", "2"),
            new TutorApproachItemDto("C", "3"),
            new TutorApproachItemDto("D", "4"),
        ]);

        Assert.Equal(3, encoded.Count);
    }

    [Fact]
    public void Decode_conserva_pipes_dentro_de_la_descripcion()
    {
        var items = ApproachItemsCodec.Decode(["Práctica|Resolver A | B en pizarra"]);

        var item = Assert.Single(items);
        Assert.Equal("Práctica", item.Title);
        Assert.Equal("Resolver A | B en pizarra", item.Description);
    }

    [Fact]
    public void Decode_de_un_item_sin_separador_lo_trata_como_titulo()
    {
        var items = ApproachItemsCodec.Decode(["Solo título"]);

        var item = Assert.Single(items);
        Assert.Equal("Solo título", item.Title);
        Assert.Equal(string.Empty, item.Description);
    }

    [Fact]
    public void Decode_de_lista_vacia_o_nula_devuelve_lista_vacia()
    {
        Assert.Empty(ApproachItemsCodec.Decode(null));
        Assert.Empty(ApproachItemsCodec.Decode([]));
    }
}
