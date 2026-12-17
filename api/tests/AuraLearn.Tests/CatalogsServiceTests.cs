using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests de los catálogos de plataforma (GET /api/catalogs): defaults cuando no
/// hay fila, lectura de la fila persistida y tolerancia a JSON corrupto.
/// </summary>
public class CatalogsServiceTests
{
    private readonly ICatalogsRepository _repository = Substitute.For<ICatalogsRepository>();
    private readonly CatalogsService _service;

    public CatalogsServiceTests()
    {
        _service = new CatalogsService(_repository);
    }

    [Fact]
    public async Task Get_sin_fila_devuelve_los_defaults()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns((PlatformCatalog?)null);

        var catalogs = await _service.GetAsync(default);

        Assert.Equal(11, catalogs.Institutions.Count);
        Assert.Equal(10, catalogs.TimeZones.Count);
        Assert.Equal(6, catalogs.Levels.Count);
        Assert.Equal(10, catalogs.SuggestedSubjects.Count);
        Assert.Equal(4, catalogs.MaxBlockSessions);
        Assert.Equal(520, catalogs.CrcPerUsd);
        Assert.Equal(7000, catalogs.PriceMinCrc);
        Assert.Equal(25000, catalogs.PriceMaxCrc);
        Assert.Equal(1000, catalogs.PriceStepCrc);
    }

    [Fact]
    public async Task Get_con_fila_guardada_bajo_el_piso_de_precio_devuelve_7000()
    {
        var stored = CatalogsJson.Defaults(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc))
            with { PriceMinCrc = 0 };
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new PlatformCatalog { Content = CatalogsJson.Serialize(stored) });

        var catalogs = await _service.GetAsync(default);

        Assert.Equal(7000, catalogs.PriceMinCrc);
    }

    [Fact]
    public async Task Get_sin_fila_incluye_las_instituciones_del_portal()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns((PlatformCatalog?)null);

        var catalogs = await _service.GetAsync(default);

        var values = catalogs.Institutions.Select(i => i.Value).ToList();
        Assert.Contains("UCR", values);
        Assert.Contains("TEC", values);
        Assert.Contains("Otro", values);
        Assert.Equal(["Universidad", "Colegio"], catalogs.InstitutionGroups);
        Assert.Equal("Colegio", catalogs.Institutions.Single(i => i.Value == "MEP").Group);
    }

    [Fact]
    public async Task Get_con_fila_persistida_devuelve_su_contenido()
    {
        var stored = CatalogsJson.Defaults(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc))
            with { MaxBlockSessions = 2, PriceMaxCrc = 40000 };

        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new PlatformCatalog { Content = CatalogsJson.Serialize(stored) });

        var catalogs = await _service.GetAsync(default);

        Assert.Equal(2, catalogs.MaxBlockSessions);
        Assert.Equal(40000, catalogs.PriceMaxCrc);
    }

    [Fact]
    public async Task Get_con_json_corrupto_cae_a_los_defaults()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new PlatformCatalog { Content = "{ esto no es json" });

        var catalogs = await _service.GetAsync(default);

        Assert.Equal(11, catalogs.Institutions.Count);
        Assert.Equal(4, catalogs.MaxBlockSessions);
    }

    [Fact]
    public async Task Get_con_contenido_vacio_cae_a_los_defaults()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new PlatformCatalog { Content = "  " });

        var catalogs = await _service.GetAsync(default);

        Assert.Equal(10, catalogs.TimeZones.Count);
    }

    [Fact]
    public void Defaults_serializan_y_deserializan_sin_perdida()
    {
        var written = CatalogsJson.Defaults(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc));

        var read = CatalogsJson.TryDeserialize(CatalogsJson.Serialize(written));

        Assert.NotNull(read);
        Assert.Equal(written.Institutions.Count, read!.Institutions.Count);
        Assert.Equal(written.TimeZones, read.TimeZones);
        Assert.Equal(written.MaxBlockSessions, read.MaxBlockSessions);
        Assert.Equal(written.CrcPerUsd, read.CrcPerUsd);
    }

    [Fact]
    public void TryDeserialize_devuelve_null_con_json_invalido()
    {
        Assert.Null(CatalogsJson.TryDeserialize("no-json"));
        Assert.Null(CatalogsJson.TryDeserialize(null));
        Assert.Null(CatalogsJson.TryDeserialize(""));
    }
}
