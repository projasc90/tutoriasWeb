using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Entities;
using NSubstitute;
using Xunit;

namespace AuraLearn.Tests;

/// <summary>
/// Tests del contenido de la landing: defaults cuando no hay fila, lectura y
/// escritura con auditoría, y el validador (secciones, iconos, tonos, enlaces,
/// conteos y longitudes).
/// </summary>
public class LandingContentServiceTests
{
    private readonly ILandingContentRepository _repository = Substitute.For<ILandingContentRepository>();
    private readonly LandingContentService _service;

    public LandingContentServiceTests()
    {
        _service = new LandingContentService(_repository, new LandingContentValidator());
    }

    // ── Lectura ──────────────────────────────────────────────────────

    [Fact]
    public async Task Get_sin_fila_devuelve_el_contenido_por_defecto()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns((LandingSettings?)null);

        var content = await _service.GetAsync(default);

        Assert.Equal("TutHoras", content.Chrome.Nav.BrandName);
        Assert.Equal(10, content.Sections.Count);
        Assert.Equal("Domina tus materias más difíciles con", content.Hero.TitleLead);
        Assert.Equal(6, content.TrustStrip.Institutions.Count);
    }

    [Fact]
    public async Task Get_con_json_corrupto_cae_a_los_defaults()
    {
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = "{ esto no es json",
            UpdatedAt = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc),
        });

        var content = await _service.GetAsync(default);

        Assert.Equal("TutHoras", content.Chrome.Nav.BrandName);
    }

    [Fact]
    public async Task Get_con_fila_valida_devuelve_el_contenido_guardado_y_su_fecha()
    {
        var stored = LandingContentJson.Defaults(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            with { Hero = LandingContentJson.Defaults(DateTime.MinValue).Hero with { TitleLead = "Titular guardado" } };
        var updatedAt = new DateTime(2026, 12, 2, 15, 30, 0, DateTimeKind.Utc);

        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(stored),
            UpdatedAt = updatedAt,
        });

        var content = await _service.GetAsync(default);

        Assert.Equal("Titular guardado", content.Hero.TitleLead);
        Assert.Equal(updatedAt, content.UpdatedAt);
    }

    // ── Escritura ────────────────────────────────────────────────────

    [Fact]
    public async Task Update_guarda_el_documento_con_auditoria_y_fecha_del_servidor()
    {
        var request = LandingContentJson.Defaults(new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var adminId = Guid.NewGuid();

        var result = await _service.UpdateAsync(request, adminId, default);

        Assert.False(result.IsInvalid);
        await _repository.Received(1).UpsertAsync(
            Arg.Is<LandingSettings>(s =>
                s.Id == LandingSettings.SingletonId &&
                s.UpdatedByUserId == adminId &&
                s.Content.Contains("\"brandName\":\"TutHoras\"", StringComparison.Ordinal)),
            Arg.Any<CancellationToken>());
        Assert.NotEqual(new DateTime(2000, 1, 1), result.Value!.UpdatedAt);
    }

    [Fact]
    public async Task Update_con_seccion_repetida_es_invalido_y_no_escribe()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var duplicated = content with
        {
            Sections =
            [
                new LandingSectionDto(LandingSectionKeys.Hero, true),
                new LandingSectionDto(LandingSectionKeys.Hero, true),
                .. content.Sections.Skip(2),
            ],
        };

        var result = await _service.UpdateAsync(duplicated, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidSections, result.ErrorCode);
        await _repository.DidNotReceive().UpsertAsync(Arg.Any<LandingSettings>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_con_hero_oculto_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var withoutHero = content with
        {
            Sections = content.Sections
                .Select(s => s.Key == LandingSectionKeys.Hero ? s with { Enabled = false } : s)
                .ToList(),
        };

        var result = await _service.UpdateAsync(withoutHero, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidSections, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_icono_fuera_del_catalogo_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var badIcon = content with
        {
            Rigor = content.Rigor with
            {
                Pillars =
                [
                    content.Rigor.Pillars[0] with { Icon = "not_a_real_symbol" },
                    .. content.Rigor.Pillars.Skip(1),
                ],
            },
        };

        var result = await _service.UpdateAsync(badIcon, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidIcon, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_tono_fuera_de_la_lista_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var badTone = content with
        {
            Testimonials = content.Testimonials with
            {
                Items =
                [
                    content.Testimonials.Items[0] with { Tone = "bg-red-500" },
                    .. content.Testimonials.Items.Skip(1),
                ],
            },
        };

        var result = await _service.UpdateAsync(badTone, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidTone, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_enlace_externo_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var external = content with
        {
            Hero = content.Hero with
            {
                Search = content.Hero.Search with { SubmitHref = "https://evil.example.com" },
            },
        };

        var result = await _service.UpdateAsync(external, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidHref, result.ErrorCode);
    }

    [Fact]
    public async Task Update_sin_instituciones_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var empty = content with
        {
            TrustStrip = content.TrustStrip with { Institutions = [] },
        };

        var result = await _service.UpdateAsync(empty, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidCount, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_variante_de_card_desconocida_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var badVariant = content with
        {
            Disciplines = content.Disciplines with
            {
                Cards =
                [
                    content.Disciplines.Cards[0] with { Variant = "neon" },
                    .. content.Disciplines.Cards.Skip(1),
                ],
            },
        };

        var result = await _service.UpdateAsync(badVariant, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidVariant, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_titulo_demasiado_largo_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var longTitle = content with
        {
            FinalCta = content.FinalCta with { Title = new string('x', 201) },
        };

        var result = await _service.UpdateAsync(longTitle, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidLength, result.ErrorCode);
    }

    [Fact]
    public void Los_defaults_del_seed_pasan_el_validador()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);

        var validation = new LandingContentValidator().Validate(content);

        Assert.True(validation.IsValid,
            string.Join(" | ", validation.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}")));
    }

    [Fact]
    public void Los_defaults_serializan_y_deserializan_sin_perdida()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);

        var roundTrip = LandingContentJson.TryDeserialize(LandingContentJson.Serialize(content));

        Assert.NotNull(roundTrip);
        Assert.Equal(content.Hero.TitleLead, roundTrip!.Hero.TitleLead);
        Assert.Equal(content.Sections.Select(s => s.Key), roundTrip.Sections.Select(s => s.Key));
        Assert.Equal(content.TrustStrip.Institutions.Count, roundTrip.TrustStrip.Institutions.Count);
    }

    // ── Página de postulación (nodo añadido después de la primera versión) ──

    [Fact]
    public void Los_defaults_del_seed_incluyen_la_pagina_de_postulacion()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);

        Assert.False(string.IsNullOrWhiteSpace(content.Postular.Badge));
        Assert.False(string.IsNullOrWhiteSpace(content.Postular.Title));
        Assert.Equal(4, content.Postular.Perks.Count);
    }

    [Fact]
    public async Task Get_con_documento_guardado_sin_postular_hereda_los_defaults()
    {
        // Documento de la primera versión del CMS: no tiene el nodo `postular`.
        var legacy = LandingContentJson.Defaults(DateTime.MinValue) with { Postular = null! };
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(legacy),
            UpdatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        });

        var content = await _service.GetAsync(default);

        Assert.NotNull(content.Postular);
        Assert.NotEmpty(content.Postular.Perks);
    }

    [Fact]
    public async Task Update_sin_ventajas_de_postulacion_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var withoutPerks = content with
        {
            Postular = content.Postular with { Perks = [] },
        };

        var result = await _service.UpdateAsync(withoutPerks, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidCount, result.ErrorCode);
        await _repository.DidNotReceive().UpsertAsync(Arg.Any<LandingSettings>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_con_icono_invalido_en_postular_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var badIcon = content with
        {
            Postular = content.Postular with
            {
                Perks = [new LandingPostularPerkDto("not_a_real_symbol", "Ventaja")],
            },
        };

        var result = await _service.UpdateAsync(badIcon, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidIcon, result.ErrorCode);
    }

    // ── Páginas legales y ayuda (nodos añadidos en 0.46.0) ───────────

    [Fact]
    public void Los_defaults_del_seed_incluyen_las_paginas_legales_y_la_ayuda()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);

        Assert.Equal(10, content.Legal!.Terms.Sections.Count);
        Assert.Equal(7, content.Legal.Privacy.Sections.Count);
        // La sección «Qué datos tratamos» es solo lista, sin párrafos.
        var datos = content.Legal.Privacy.Sections[0];
        Assert.Empty(datos.Paragraphs);
        Assert.Equal(5, datos.Bullets!.Count);

        Assert.Equal(8, content.Help!.Items.Count);
        Assert.False(string.IsNullOrWhiteSpace(content.Help.ContactTitle));
    }

    [Fact]
    public async Task Get_con_documento_guardado_sin_legal_ni_help_hereda_los_defaults()
    {
        // Documento anterior a 0.46.0: sin `legal` ni `help`.
        var legacy = LandingContentJson.Defaults(DateTime.MinValue) with { Legal = null, Help = null };
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(legacy),
            UpdatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        });

        var content = await _service.GetAsync(default);

        Assert.NotEmpty(content.Legal!.Terms.Sections);
        Assert.NotEmpty(content.Help!.Items);
    }

    [Fact]
    public async Task Update_conserva_la_fecha_legal_si_solo_cambio_la_portada()
    {
        var stored = LandingContentJson.Defaults(DateTime.MinValue);
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(stored),
            UpdatedAt = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc),
        });

        // Se edita el hero y se envía el documento completo (como hace el editor).
        var edited = stored with
        {
            Hero = stored.Hero with { TitleLead = "Nuevo titular" },
        };

        var result = await _service.UpdateAsync(edited, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        // El seed marca el 6 de diciembre (06:00Z = medianoche en Costa Rica):
        // editar la portada no reescribe esa fecha.
        var seedDate = new DateTime(2026, 12, 6, 6, 0, 0, DateTimeKind.Utc);
        Assert.Equal(seedDate, result.Value!.Legal!.Terms.UpdatedAt);
        Assert.Equal(seedDate, result.Value.Legal.Privacy.UpdatedAt);
    }

    [Fact]
    public async Task Update_avanza_la_fecha_solo_de_la_pagina_legal_editada()
    {
        var stored = LandingContentJson.Defaults(DateTime.MinValue);
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(stored),
            UpdatedAt = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc),
        });

        var terms = stored.Legal!.Terms;
        var edited = stored with
        {
            Legal = stored.Legal with
            {
                Terms = terms with
                {
                    Sections =
                    [
                        .. terms.Sections.Take(terms.Sections.Count - 1),
                        terms.Sections[^1] with { Paragraphs = ["Texto nuevo de contacto."] },
                    ],
                },
            },
        };

        var before = DateTime.UtcNow;
        var result = await _service.UpdateAsync(edited, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.True(result.Value!.Legal!.Terms.UpdatedAt >= before);
        // Privacidad no cambió: mantiene la fecha del seed.
        Assert.Equal(new DateTime(2026, 12, 6, 6, 0, 0, DateTimeKind.Utc),
            result.Value.Legal.Privacy.UpdatedAt);
    }

    [Fact]
    public async Task Update_con_parrafo_legal_de_mas_de_2000_caracteres_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var terms = content.Legal!.Terms;
        var huge = content with
        {
            Legal = content.Legal with
            {
                Terms = terms with
                {
                    Sections =
                    [
                        .. terms.Sections.Take(terms.Sections.Count - 1),
                        terms.Sections[^1] with { Paragraphs = [new string('a', 2001)] },
                    ],
                },
            },
        };

        var result = await _service.UpdateAsync(huge, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidLength, result.ErrorCode);
    }

    [Fact]
    public async Task Update_con_seccion_legal_sin_parrafos_ni_vinetas_es_invalido()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var terms = content.Legal!.Terms;
        var empty = content with
        {
            Legal = content.Legal with
            {
                Terms = terms with
                {
                    Sections =
                    [
                        .. terms.Sections.Take(terms.Sections.Count - 1),
                        terms.Sections[^1] with { Paragraphs = [], Bullets = null },
                    ],
                },
            },
        };

        var result = await _service.UpdateAsync(empty, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidCount, result.ErrorCode);
    }

    // ── Navegación: visibilidad por enlace y URLs externas ───────────

    [Fact]
    public async Task Update_deja_pasar_urls_https_en_el_menu_y_el_pie()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var withExternal = content with
        {
            Chrome = content.Chrome with
            {
                Nav = content.Chrome.Nav with
                {
                    Items =
                    [
                        new LandingNavItemDto("Blog", "https://tuthoras.study/blog"),
                        .. content.Chrome.Nav.Items,
                    ],
                },
            },
        };

        var result = await _service.UpdateAsync(withExternal, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        await _repository.Received(1).UpsertAsync(Arg.Any<LandingSettings>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("//evil.example.com/ruta")]
    public async Task Update_rechaza_esquemas_peligrosos_en_la_navegacion(string href)
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var bad = content with
        {
            Chrome = content.Chrome with
            {
                Nav = content.Chrome.Nav with
                {
                    Items = [new LandingNavItemDto("Malicioso", href)],
                },
            },
        };

        var result = await _service.UpdateAsync(bad, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidHref, result.ErrorCode);
    }

    [Fact]
    public async Task Update_conserva_un_enlace_oculto_y_lo_normaliza_a_booleano()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var hidden = content with
        {
            Chrome = content.Chrome with
            {
                Nav = content.Chrome.Nav with
                {
                    Items = [new LandingNavItemDto("Oculto", "/tutores", Hidden: true)],
                },
            },
        };

        var result = await _service.UpdateAsync(hidden, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
        Assert.True(result.Value!.Chrome.Nav.Items[0].Hidden);
    }

    // ── Recuadro del hero: imagen e interruptores ──────────────────

    [Fact]
    public async Task Get_normaliza_los_interruptores_del_recuadro_a_verdadero()
    {
        // Documento guardado antes de existir los interruptores.
        var legacy = LandingContentJson.Defaults(DateTime.MinValue) with
        {
            Hero = LandingContentJson.Defaults(DateTime.MinValue).Hero with
            {
                Showcase = LandingContentJson.Defaults(DateTime.MinValue).Hero.Showcase with
                {
                    ShowLiveLabel = null,
                    ShowSessionCard = null,
                    ShowRating = null,
                },
            },
        };
        _repository.GetAsync(Arg.Any<CancellationToken>()).Returns(new LandingSettings
        {
            Content = LandingContentJson.Serialize(legacy),
            UpdatedAt = DateTime.UtcNow,
        });

        var content = await _service.GetAsync(default);

        Assert.True(content.Hero.Showcase.ShowLiveLabel);
        Assert.True(content.Hero.Showcase.ShowSessionCard);
        Assert.True(content.Hero.Showcase.ShowRating);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:image/png;base64,AAAA")]
    public async Task Update_rechaza_una_imagen_del_hero_con_esquema_peligroso(string imagePath)
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var bad = content with
        {
            Hero = content.Hero with
            {
                Showcase = content.Hero.Showcase with { ImagePath = imagePath },
            },
        };

        var result = await _service.UpdateAsync(bad, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidHref, result.ErrorCode);
    }

    [Fact]
    public async Task Update_acepta_una_imagen_del_hero_con_url_https()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var withImage = content with
        {
            Hero = content.Hero with
            {
                Showcase = content.Hero.Showcase with
                {
                    ImagePath = "https://cdn.example.com/hero.jpg",
                },
            },
        };

        var result = await _service.UpdateAsync(withImage, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid);
    }

    // ── Reporte de errores: todos, con su campo ──────────────────────

    [Fact]
    public async Task Update_devuelve_todos_los_errores_con_el_campo_que_los_provoca()
    {
        // Dos enlaces inválidos en lugares distintos: antes solo se reportaba el
        // primero y con un mensaje genérico.
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var broken = content with
        {
            Chrome = content.Chrome with
            {
                Nav = content.Chrome.Nav with
                {
                    Items = [new LandingNavItemDto("Malo", "javascript:alert(1)")],
                },
                Footer = content.Chrome.Footer with
                {
                    Columns =
                    [
                        new LandingFooterColumnDto("Columna", [new LandingLinkDto("Malo", "//evil.test")]),
                    ],
                },
            },
        };

        var result = await _service.UpdateAsync(broken, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.NotNull(result.Errors);
        Assert.True(result.Errors!.Count >= 2);
        Assert.Contains(result.Errors, e => e.Property == "chrome.nav.items");
        Assert.Contains(result.Errors, e => e.Property == "chrome.footer.columns[0].links");
        Assert.All(result.Errors, e => Assert.Equal(LandingContentErrors.InvalidHref, e.Code));
    }

    [Fact]
    public async Task Update_el_error_de_la_imagen_apunta_al_campo_de_la_imagen_no_a_los_enlaces()
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var broken = content with
        {
            Hero = content.Hero with
            {
                Showcase = content.Hero.Showcase with { ImagePath = "javascript:alert(1)" },
            },
        };

        var result = await _service.UpdateAsync(broken, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        var fieldError = Assert.Single(result.Errors!);
        Assert.Equal("hero.showcase.imagePath", fieldError.Property);
    }

    [Theory]
    [InlineData("a1b2c3d4e5f60718293a4b5c6d7e8f90/landing/hero.png")]
    [InlineData("a1b2c3d4e5f60718293a4b5c6d7e8f90/landing/foto.webp")]
    [InlineData("/api/landing/hero-image")]
    [InlineData("https://cdn.example.com/hero.jpg")]
    public async Task Update_acepta_la_ruta_que_devuelve_el_storage_al_subir_la_imagen(string imagePath)
    {
        // Regresión: la ruta del storage es «{guid:N}/landing/{archivo}», SIN
        // barra inicial. Se validaba con la regla de enlaces y se rechazaba, así
        // que una imagen recién subida no se podía guardar nunca.
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var withImage = content with
        {
            Hero = content.Hero with
            {
                Showcase = content.Hero.Showcase with { ImagePath = imagePath },
            },
        };

        var result = await _service.UpdateAsync(withImage, Guid.NewGuid(), default);

        Assert.False(result.IsInvalid, result.ErrorMessage);
    }

    [Theory]
    [InlineData("a1b2c3d4e5f60718293a4b5c6d7e8f90/comprobante/recibo.png")]
    [InlineData("../landing/hero.png")]
    [InlineData("landing/hero.png")]
    [InlineData("a1b2c3d4e5f60718293a4b5c6d7e8f90/landing/sub/hero.png")]
    public async Task Update_rechaza_una_ruta_de_imagen_que_no_es_de_la_categoria_landing(string imagePath)
    {
        var content = LandingContentJson.Defaults(DateTime.MinValue);
        var bad = content with
        {
            Hero = content.Hero with
            {
                Showcase = content.Hero.Showcase with { ImagePath = imagePath },
            },
        };

        var result = await _service.UpdateAsync(bad, Guid.NewGuid(), default);

        Assert.True(result.IsInvalid);
        Assert.Equal(LandingContentErrors.InvalidHref, result.ErrorCode);
    }
}
