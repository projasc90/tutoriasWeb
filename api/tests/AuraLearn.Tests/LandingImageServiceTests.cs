using System.Text;
using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests de la imagen del recuadro del hero. El endpoint que la sirve es
/// <b>anónimo</b>, así que la guarda importante es que solo abra archivos de la
/// categoría <c>landing</c>: una ruta de comprobante o de documento en el
/// documento de la landing no debe hacerse pública.
/// </summary>
public class LandingImageServiceTests
{
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ILandingContentRepository _repository = Substitute.For<ILandingContentRepository>();
    private readonly LandingImageService _service;

    public LandingImageServiceTests()
    {
        _service = new LandingImageService(_storage, _repository);
    }

    private void SetImagePath(string? imagePath)
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue) with
        {
            Hero = LandingContentJson.Defaults(DateTime.MinValue).Hero with
            {
                Showcase = LandingContentJson.Defaults(DateTime.MinValue).Hero.Showcase with
                {
                    ImagePath = imagePath,
                },
            },
        };

        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(content),
            UpdatedAt = DateTime.UtcNow,
        });
    }

    [Fact]
    public async Task GetHeroImage_sin_documento_devuelve_null()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns((LandingSettings?)null);

        Assert.Null(await _service.GetHeroImageAsync(default));
    }

    [Fact]
    public async Task GetHeroImage_sin_imagen_devuelve_null()
    {
        SetImagePath(null);

        Assert.Null(await _service.GetHeroImageAsync(default));
        await _storage.DidNotReceive().OpenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetHeroImage_con_url_externa_no_toca_el_storage()
    {
        SetImagePath("https://cdn.example.com/hero.jpg");

        Assert.Null(await _service.GetHeroImageAsync(default));
        await _storage.DidNotReceive().OpenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("abc123/comprobante/archivo.png")]
    [InlineData("abc123/identificacion/cedula.pdf")]
    [InlineData("abc123/photo/foto.jpg")]
    [InlineData("comprobante/archivo.png")]
    public async Task GetHeroImage_rechaza_rutas_que_no_son_de_la_categoria_landing(string path)
    {
        SetImagePath(path);

        Assert.Null(await _service.GetHeroImageAsync(default));
        await _storage.DidNotReceive().OpenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetHeroImage_sirve_una_imagen_de_la_categoria_landing()
    {
        SetImagePath("abc123/landing/hero.png");
        var stream = new MemoryStream(Encoding.UTF8.GetBytes("png"));
        _storage.OpenAsync("abc123/landing/hero.png", Arg.Any<CancellationToken>()).Returns(stream);

        var image = await _service.GetHeroImageAsync(default);

        Assert.NotNull(image);
        Assert.Equal("image/png", image!.ContentType);
        Assert.Same(stream, image.Content);
    }

    [Fact]
    public async Task Upload_rechaza_un_archivo_que_no_es_imagen()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("pdf"));

        var result = await _service.UploadAsync(
            Guid.NewGuid(), "comprobante.pdf", "application/pdf", 100, stream, default);

        Assert.True(result.IsInvalid);
        await _storage.DidNotReceive()
            .SaveLandingImageAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Upload_rechaza_una_imagen_que_supera_el_tope()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("png"));

        var result = await _service.UploadAsync(
            Guid.NewGuid(), "hero.png", "image/png", LandingImageService.MaxSizeBytes + 1, stream, default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Upload_guarda_la_imagen_y_devuelve_la_ruta()
    {
        var adminId = Guid.NewGuid();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("png"));
        _storage.SaveLandingImageAsync(adminId, "hero.png", Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns("ruta/landing/hero.png");

        var result = await _service.UploadAsync(adminId, "hero.png", "image/png", 100, stream, default);

        Assert.False(result.IsInvalid);
        Assert.Equal("ruta/landing/hero.png", result.StoragePath);
    }

    // ── Confirmación de una subida directa (ADR-009) ─────────────────

    [Fact]
    public async Task Confirm_acepta_un_blob_que_existe_con_el_tamano_declarado()
    {
        var adminId = Guid.NewGuid();
        var path = $"{adminId:N}/landing/hero.png";
        _storage.GetInfoAsync(path, Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(2048, "image/png"));

        var result = await _service.ConfirmAsync(adminId, path, 2048, "image/png", default);

        Assert.False(result.IsInvalid);
        Assert.Equal(path, result.StoragePath);
    }

    [Fact]
    public async Task Confirm_rechaza_un_blob_que_no_existe_en_el_store()
    {
        var adminId = Guid.NewGuid();
        var path = $"{adminId:N}/landing/hero.png";
        // Store privado o subida interrumpida: la ruta no resuelve.
        _storage.GetInfoAsync(path, Arg.Any<CancellationToken>()).Returns((StoredFileInfo?)null);

        var result = await _service.ConfirmAsync(adminId, path, 2048, "image/png", default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Confirm_rechaza_una_ruta_de_otro_usuario()
    {
        var adminId = Guid.NewGuid();
        var path = $"{Guid.NewGuid():N}/landing/hero.png";

        var result = await _service.ConfirmAsync(adminId, path, 2048, "image/png", default);

        Assert.True(result.IsInvalid);
        await _storage.DidNotReceive().GetInfoAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_rechaza_un_blob_con_tamano_distinto_al_declarado()
    {
        var adminId = Guid.NewGuid();
        var path = $"{adminId:N}/landing/hero.png";
        _storage.GetInfoAsync(path, Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(999_999, "image/png"));

        var result = await _service.ConfirmAsync(adminId, path, 2048, "image/png", default);

        Assert.True(result.IsInvalid);
    }

    [Fact]
    public async Task Confirm_rechaza_un_blob_que_no_es_imagen()
    {
        var adminId = Guid.NewGuid();
        var path = $"{adminId:N}/landing/hero.pdf";
        _storage.GetInfoAsync(path, Arg.Any<CancellationToken>())
            .Returns(new StoredFileInfo(2048, "application/pdf"));

        var result = await _service.ConfirmAsync(adminId, path, 2048, "application/pdf", default);

        Assert.True(result.IsInvalid);
    }
}
