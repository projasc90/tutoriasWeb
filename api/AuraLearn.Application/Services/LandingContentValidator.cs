using AuraLearn.Application.Dto;
using FluentValidation;
using FluentValidation.Results;

namespace AuraLearn.Application.Services;

/// <summary>
/// Valida el documento completo de la landing: forma de las secciones, conteos
/// razonables, iconos/tonos de la lista cerrada, enlaces internos y longitudes
/// de texto. Es la única puerta de escritura: el navegador nunca decide qué es
/// válido.
/// </summary>
public class LandingContentValidator : AbstractValidator<LandingContentDto>
{
    private const int MaxShort = 120;     // etiquetas, insignias, iniciales
    private const int MaxTitle = 200;     // títulos y preguntas
    private const int MaxLong = 900;      // párrafos, respuestas y testimonios
    private const int MaxUrl = 300;
    private const int MaxInitials = 4;

    /// <summary>
    /// Cláusula de un documento legal. Más largo que un párrafo de landing
    /// (900) porque una cláusula completa —requisitos, plazos, excepciones— no
    /// cabe en una tarjeta; más corto que nada razonable para evitar que el
    /// documento único crezca sin control (el PUT reemplaza todo el JSON).
    /// </summary>
    private const int MaxLegalParagraph = 2000;

    public LandingContentValidator()
    {
        RuleFor(x => x.Sections).Custom(ValidateSections);
        RuleFor(x => x.Chrome).Custom(ValidateChrome);
        RuleFor(x => x.Hero).Custom(ValidateHero);
        RuleFor(x => x.TrustStrip).Custom(ValidateTrustStrip);
        RuleFor(x => x.Rigor).Custom(ValidateRigor);
        RuleFor(x => x.Disciplines).Custom(ValidateDisciplines);
        RuleFor(x => x.Mentors).Custom(ValidateMentors);
        RuleFor(x => x.Steps).Custom(ValidateSteps);
        RuleFor(x => x.Testimonials).Custom(ValidateTestimonials);
        RuleFor(x => x.TutorCta).Custom(ValidateTutorCta);
        RuleFor(x => x.Faq).Custom(ValidateFaq);
        RuleFor(x => x.FinalCta).Custom(ValidateFinalCta);
        RuleFor(x => x.Postular).Custom(ValidatePostular);
        RuleFor(x => x.Legal).Custom(ValidateLegal);
        RuleFor(x => x.Help).Custom(ValidateHelp);
        RuleFor(x => x).Custom(ValidateIcons);
        RuleFor(x => x).Custom(ValidateTones);
        RuleFor(x => x).Custom(ValidateTexts);
    }

    // ── Secciones ────────────────────────────────────────────────────

    private static void ValidateSections(
        IReadOnlyList<LandingSectionDto>? sections, ValidationContext<LandingContentDto> ctx)
    {
        if (sections is null || sections.Count == 0)
        {
            Fail(ctx, "sections", LandingContentErrors.InvalidSections,
                "El contenido debe declarar las secciones de la página.");
            return;
        }

        if (sections.Count != LandingSectionKeys.All.Count
            || sections.Select(s => s.Key).Distinct(StringComparer.Ordinal).Count() != sections.Count
            || sections.Any(s => !LandingSectionKeys.All.Contains(s.Key, StringComparer.Ordinal))
            || LandingSectionKeys.All.Any(key => sections.All(s => s.Key != key)))
        {
            Fail(ctx, "sections", LandingContentErrors.InvalidSections,
                "Deben aparecer exactamente las 10 secciones de la landing, sin repetir ni agregar.");
        }

        if (sections.All(s => s.Key != LandingSectionKeys.Hero) || !sections.First(s => s.Key == LandingSectionKeys.Hero).Enabled)
        {
            Fail(ctx, "sections", LandingContentErrors.InvalidSections,
                "La sección del hero no se puede ocultar.");
        }
    }

    // ── Chrome (header + footer) ─────────────────────────────────────

    private static void ValidateChrome(LandingChromeDto? chrome, ValidationContext<LandingContentDto> ctx)
    {
        if (chrome is null || chrome.Nav is null || chrome.Footer is null)
        {
            Fail(ctx, "chrome", LandingContentErrors.Invalid, "Faltan los textos del encabezado o del pie de página.");
            return;
        }

        var nav = chrome.Nav;
        if (!InRange(nav.Items?.Count, 1, 8))
            FailCount(ctx, "chrome.nav.items", "El menú debe tener entre 1 y 8 enlaces.");
        EnsureHrefsAllowExternal(ctx, "chrome.nav.items", nav.Items?.Select(i => i.Href));
        if (!InRange(nav.BrandLetter?.Length, 1, 2))
        {
            Fail(ctx, "chrome.nav.brandLetter", LandingContentErrors.InvalidLength,
                "El monograma de la marca debe tener 1 o 2 caracteres.");
        }

        var footer = chrome.Footer;
        if (!InRange(footer.Badges?.Count, 0, 4))
            FailCount(ctx, "chrome.footer.badges", "El pie admite hasta 4 distintivos.");
        if (!InRange(footer.Columns?.Count, 1, 6))
            FailCount(ctx, "chrome.footer.columns", "El pie debe tener entre 1 y 6 columnas.");

        foreach (var (column, index) in (footer.Columns ?? []).Select((c, i) => (c, i)))
        {
            if (!InRange(column.Links?.Count, 0, 8))
                FailCount(ctx, $"chrome.footer.columns[{index}].links", "Cada columna admite hasta 8 enlaces.");
            EnsureHrefsAllowExternal(
                ctx, $"chrome.footer.columns[{index}].links", column.Links?.Select(l => l.Href));
        }

        if (!InRange(footer.BrandLetter?.Length, 1, 2))
        {
            Fail(ctx, "chrome.footer.brandLetter", LandingContentErrors.InvalidLength,
                "El monograma del pie debe tener 1 o 2 caracteres.");
        }
    }

    // ── Hero ─────────────────────────────────────────────────────────

    private static void ValidateHero(LandingHeroDto? hero, ValidationContext<LandingContentDto> ctx)
    {
        if (hero is null || hero.Search is null || hero.Showcase is null)
        {
            Fail(ctx, "hero", LandingContentErrors.Invalid, "Faltan los textos del hero o de su buscador.");
            return;
        }

        if (!InRange(hero.Badges?.Count, 0, 4))
            FailCount(ctx, "hero.badges", "El hero admite hasta 4 distintivos.");
        // `levelLabel`/`levelOptions` siguen en el contrato por compatibilidad con
        // documentos ya guardados, pero el directorio no filtra por nivel
        // (Tutor no tiene esa columna), así que el hero ya no lo muestra. Se deja
        // opcional (0 opciones) para que un documento antiguo o nuevo guarde igual.
        if (!InRange(hero.Search.LevelOptions?.Count, 0, 8))
            FailCount(ctx, "hero.search.levelOptions", "El nivel académico admite hasta 8 opciones.");
        if (!InRange(hero.Search.AvailabilityOptions?.Count, 1, 6))
            FailCount(ctx, "hero.search.availabilityOptions", "La disponibilidad necesita entre 1 y 6 opciones.");
        if (!InRange(hero.Search.FrequentTags?.Count, 0, 8))
            FailCount(ctx, "hero.search.frequentTags", "Se admiten hasta 8 materias frecuentes.");

        EnsureHrefs(ctx, "hero.search.submitHref", [hero.Search.SubmitHref]);
        if (!InRange(hero.Showcase.SessionInitials?.Length, 1, MaxInitials))
        {
            Fail(ctx, "hero.showcase.sessionInitials", LandingContentErrors.InvalidLength,
                "Las iniciales de la sesión deben tener entre 1 y 4 caracteres.");
        }

        EnsureLandingImage(ctx, "hero.showcase.imagePath", hero.Showcase.ImagePath);
    }

    // ── Franja de instituciones ──────────────────────────────────────

    private static void ValidateTrustStrip(LandingTrustStripDto? trust, ValidationContext<LandingContentDto> ctx)
    {
        if (trust is null)
        {
            Fail(ctx, "trustStrip", LandingContentErrors.Invalid, "Falta el contenido de la franja de instituciones.");
            return;
        }

        if (!InRange(trust.Institutions?.Count, 1, 12))
            FailCount(ctx, "trustStrip.institutions", "La franja debe tener entre 1 y 12 instituciones.");
    }

    // ── Rigor ────────────────────────────────────────────────────────

    private static void ValidateRigor(LandingRigorDto? rigor, ValidationContext<LandingContentDto> ctx)
    {
        if (rigor is null)
        {
            Fail(ctx, "rigor", LandingContentErrors.Invalid, "Falta el contenido de la sección de excelencia.");
            return;
        }

        if (!InRange(rigor.Pillars?.Count, 1, 8))
            FailCount(ctx, "rigor.pillars", "La sección admite entre 1 y 8 pilares.");
    }

    // ── Disciplinas ──────────────────────────────────────────────────

    private static void ValidateDisciplines(LandingDisciplinesDto? disciplines, ValidationContext<LandingContentDto> ctx)
    {
        if (disciplines is null)
        {
            Fail(ctx, "disciplines", LandingContentErrors.Invalid, "Falta el contenido del catálogo de disciplinas.");
            return;
        }

        if (!InRange(disciplines.Cards?.Count, 1, 12))
            FailCount(ctx, "disciplines.cards", "El catálogo admite entre 1 y 12 tarjetas.");

        EnsureHrefs(ctx, "disciplines.linkHref", [disciplines.LinkHref]);

        foreach (var (card, index) in (disciplines.Cards ?? []).Select((c, i) => (c, i)))
        {
            if (card.Variant is null || !LandingContentOptions.DisciplineVariants.Contains(card.Variant))
            {
                Fail(ctx, $"disciplines.cards[{index}].variant", LandingContentErrors.InvalidVariant,
                    "La variante de la tarjeta debe ser «default» o «featured».");
            }

            if (!InRange(card.Tags?.Count, 0, 6))
                FailCount(ctx, $"disciplines.cards[{index}].tags", "Cada tarjeta admite hasta 6 etiquetas.");
        }
    }

    // ── Mentores ─────────────────────────────────────────────────────

    private static void ValidateMentors(LandingMentorsDto? mentors, ValidationContext<LandingContentDto> ctx)
    {
        if (mentors is null)
            Fail(ctx, "mentors", LandingContentErrors.Invalid, "Faltan los textos de tutores destacados.");
    }

    // ── Pasos ────────────────────────────────────────────────────────

    private static void ValidateSteps(LandingStepsDto? steps, ValidationContext<LandingContentDto> ctx)
    {
        if (steps is null)
        {
            Fail(ctx, "steps", LandingContentErrors.Invalid, "Falta el contenido de «paso a paso».");
            return;
        }

        if (!InRange(steps.Items?.Count, 1, 6))
            FailCount(ctx, "steps.items", "La sección admite entre 1 y 6 pasos.");
    }

    // ── Testimonios ──────────────────────────────────────────────────

    private static void ValidateTestimonials(LandingTestimonialsDto? testimonials, ValidationContext<LandingContentDto> ctx)
    {
        if (testimonials is null)
        {
            Fail(ctx, "testimonials", LandingContentErrors.Invalid, "Falta el contenido de testimonios.");
            return;
        }

        if (!InRange(testimonials.Items?.Count, 0, 12))
            FailCount(ctx, "testimonials.items", "Se admiten hasta 12 testimonios.");

        foreach (var (item, index) in (testimonials.Items ?? []).Select((t, i) => (t, i)))
        {
            if (!InRange(item.Initials?.Length, 1, MaxInitials))
            {
                Fail(ctx, $"testimonials.items[{index}].initials", LandingContentErrors.InvalidLength,
                    "Las iniciales del testimonio deben tener entre 1 y 4 caracteres.");
            }
        }
    }

    // ── CTA de tutores ───────────────────────────────────────────────

    private static void ValidateTutorCta(LandingTutorCtaDto? cta, ValidationContext<LandingContentDto> ctx)
    {
        if (cta is null)
        {
            Fail(ctx, "tutorCta", LandingContentErrors.Invalid, "Falta el contenido del bloque de tutores.");
            return;
        }

        if (!InRange(cta.Pros?.Count, 1, 6))
            FailCount(ctx, "tutorCta.pros", "El bloque admite entre 1 y 6 ventajas.");

        EnsureHrefs(ctx, "tutorCta", [cta.PrimaryHref, cta.SecondaryHref]);
    }

    // ── FAQ ──────────────────────────────────────────────────────────

    private static void ValidateFaq(LandingFaqDto? faq, ValidationContext<LandingContentDto> ctx)
    {
        if (faq is null)
        {
            Fail(ctx, "faq", LandingContentErrors.Invalid, "Falta el contenido de preguntas frecuentes.");
            return;
        }

        if (!InRange(faq.Items?.Count, 0, 12))
            FailCount(ctx, "faq.items", "Se admiten hasta 12 preguntas frecuentes.");
    }

    // ── CTA final ────────────────────────────────────────────────────

    private static void ValidateFinalCta(LandingFinalCtaDto? finalCta, ValidationContext<LandingContentDto> ctx)
    {
        if (finalCta is null)
        {
            Fail(ctx, "finalCta", LandingContentErrors.Invalid, "Falta el contenido del cierre.");
            return;
        }

        EnsureHrefs(ctx, "finalCta", [finalCta.PrimaryHref, finalCta.SecondaryHref]);
    }

    // ── Postulación (página /postular) ───────────────────────────────

    private static void ValidatePostular(LandingPostularDto? postular, ValidationContext<LandingContentDto> ctx)
    {
        if (postular is null)
        {
            Fail(ctx, "postular", LandingContentErrors.Invalid, "Falta el contenido de la página de postulación.");
            return;
        }

        if (!InRange(postular.Perks?.Count, 1, 6))
            FailCount(ctx, "postular.perks", "La página de postulación admite entre 1 y 6 ventajas.");
    }

    // ── Páginas legales (/terminos y /privacidad) ──────────────────

    private static void ValidateLegal(LandingLegalDto? legal, ValidationContext<LandingContentDto> ctx)
    {
        if (legal is null)
        {
            Fail(ctx, "legal", LandingContentErrors.Invalid, "Falta el contenido de las páginas legales.");
            return;
        }

        ValidateLegalPage("legal.terms", legal.Terms, ctx);
        ValidateLegalPage("legal.privacy", legal.Privacy, ctx);
    }

    /// <summary>
    /// Una página legal necesita titular y entre 2 y 20 secciones; cada sección,
    /// un encabezado y al menos un párrafo (una sección vacía se renderiza como
    /// un título huérfano).
    /// </summary>
    private static void ValidateLegalPage(
        string path, LandingLegalPageDto? page, ValidationContext<LandingContentDto> ctx)
    {
        if (page is null)
        {
            Fail(ctx, path, LandingContentErrors.Invalid, "Falta una de las páginas legales.");
            return;
        }

        if (!InRange(page.Sections?.Count, 2, 20))
            FailCount(ctx, $"{path}.sections", "La página admite entre 2 y 20 secciones.");

        foreach (var (section, i) in (page.Sections ?? []).Select((x, i) => (x, i)))
        {
            if (!InRange(section.Paragraphs?.Count, 0, 8))
                FailCount(ctx, $"{path}.sections[{i}].paragraphs",
                    "Cada sección admite hasta 8 párrafos.");

            if (section.Bullets is { Count: > 10 })
                FailCount(ctx, $"{path}.sections[{i}].bullets",
                    "Cada sección admite hasta 10 viñetas.");

            // Una sección solo con encabezado se renderiza como un título huérfano.
            // Hay secciones legítimas con solo lista (p. ej. «Qué datos tratamos»),
            // por eso se exige párrafo **o** viñetas, no ambas.
            if ((section.Paragraphs?.Count ?? 0) == 0 && (section.Bullets?.Count ?? 0) == 0)
                FailCount(ctx, $"{path}.sections[{i}]",
                    "Cada sección necesita al menos un párrafo o una viñeta.");
        }
    }

    // ── Página de ayuda (/ayuda) ────────────────────────────────────

    private static void ValidateHelp(LandingHelpDto? help, ValidationContext<LandingContentDto> ctx)
    {
        if (help is null)
        {
            Fail(ctx, "help", LandingContentErrors.Invalid, "Falta el contenido de la página de ayuda.");
            return;
        }

        if (!InRange(help.Items?.Count, 1, 30))
            FailCount(ctx, "help.items", "La página de ayuda admite entre 1 y 30 preguntas.");
    }

    // ── Iconos y tonos ───────────────────────────────────────────────

    private static void ValidateIcons(LandingContentDto content, ValidationContext<LandingContentDto> ctx)
    {
        var icons = Icons(content).ToList();
        // Los iconos vacíos son válidos: institución/card sin icono se pinta sin él.
        var invalid = icons
            .Where(i => !string.IsNullOrWhiteSpace(i.Icon) && !LandingContentOptions.IsIcon(i.Icon))
            .Select(i => i.Path)
            .ToList();
        if (invalid.Count > 0)
        {
            Fail(ctx, invalid[0], LandingContentErrors.InvalidIcon,
                "Hay iconos que no están en el catálogo permitido de Material Symbols.");
        }
    }

    private static void ValidateTones(LandingContentDto content, ValidationContext<LandingContentDto> ctx)
    {
        var tones = Tones(content).ToList();
        var invalid = tones.Where(t => !LandingContentOptions.IsTone(t.Tone)).Select(t => t.Path).ToList();
        if (invalid.Count > 0)
        {
            Fail(ctx, invalid[0], LandingContentErrors.InvalidTone,
                "Hay tonos de color que no están en la lista permitida.");
        }
    }

    private static IEnumerable<(string Path, string? Icon)> Icons(LandingContentDto content)
    {
        foreach (var (badge, i) in (content.Chrome?.Footer?.Badges ?? []).Select((b, i) => (b, i)))
            yield return ($"chrome.footer.badges[{i}].icon", badge.Icon);

        foreach (var (badge, i) in (content.Hero?.Badges ?? []).Select((b, i) => (b, i)))
            yield return ($"hero.badges[{i}].icon", badge.Icon);

        foreach (var (item, i) in (content.TrustStrip?.Institutions ?? []).Select((x, i) => (x, i)))
            yield return ($"trustStrip.institutions[{i}].icon", item.Icon);

        foreach (var (pillar, i) in (content.Rigor?.Pillars ?? []).Select((p, i) => (p, i)))
        {
            yield return ($"rigor.pillars[{i}].icon", pillar.Icon);
            yield return ($"rigor.pillars[{i}].footerIcon", pillar.FooterIcon);
        }

        foreach (var (card, i) in (content.Disciplines?.Cards ?? []).Select((c, i) => (c, i)))
        {
            yield return ($"disciplines.cards[{i}].icon", card.Icon);
            yield return ($"disciplines.cards[{i}].footerIcon", card.FooterIcon);
        }

        foreach (var (step, i) in (content.Steps?.Items ?? []).Select((s, i) => (s, i)))
            yield return ($"steps.items[{i}].icon", step.Icon);

        foreach (var (perk, i) in (content.Postular?.Perks ?? []).Select((p, i) => (p, i)))
            yield return ($"postular.perks[{i}].icon", perk.Icon);
    }

    private static IEnumerable<(string Path, string? Tone)> Tones(LandingContentDto content)
    {
        foreach (var (item, i) in (content.TrustStrip?.Institutions ?? []).Select((x, i) => (x, i)))
            yield return ($"trustStrip.institutions[{i}].tone", item.Tone);

        foreach (var (item, i) in (content.Testimonials?.Items ?? []).Select((x, i) => (x, i)))
            yield return ($"testimonials.items[{i}].tone", item.Tone);
    }

    // ── Longitudes y campos obligatorios ─────────────────────────────

    private static void ValidateTexts(LandingContentDto content, ValidationContext<LandingContentDto> ctx)
    {
        foreach (var (path, text, max, required) in Texts(content))
        {
            if (required && string.IsNullOrWhiteSpace(text))
            {
                Fail(ctx, path, LandingContentErrors.InvalidLength, "Este campo es obligatorio.");
            }
            else if (text is not null && text.Length > max)
            {
                Fail(ctx, path, LandingContentErrors.InvalidLength,
                    $"El texto supera el máximo de {max} caracteres.");
            }
        }
    }

    private static IEnumerable<(string Path, string? Text, int Max, bool Required)> Texts(LandingContentDto content)
    {
        var nav = content.Chrome?.Nav;
        yield return ("chrome.nav.brandName", nav?.BrandName, MaxShort, true);
        yield return ("chrome.nav.loginLabel", nav?.LoginLabel, MaxShort, true);
        yield return ("chrome.nav.panelLabel", nav?.PanelLabel, MaxShort, true);
        yield return ("chrome.nav.logoutLabel", nav?.LogoutLabel, MaxShort, true);
        foreach (var (item, i) in (nav?.Items ?? []).Select((x, i) => (x, i)))
            yield return ($"chrome.nav.items[{i}].label", item.Label, MaxShort, true);

        var footer = content.Chrome?.Footer;
        yield return ("chrome.footer.brandName", footer?.BrandName, MaxShort, true);
        yield return ("chrome.footer.description", footer?.Description, MaxLong, true);
        yield return ("chrome.footer.copyright", footer?.Copyright, MaxShort, true);
        yield return ("chrome.footer.footnote", footer?.Footnote, MaxShort, true);
        foreach (var (badge, i) in (footer?.Badges ?? []).Select((x, i) => (x, i)))
            yield return ($"chrome.footer.badges[{i}].text", badge.Text, MaxShort, true);
        foreach (var (column, i) in (footer?.Columns ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"chrome.footer.columns[{i}].title", column.Title, MaxShort, true);
            foreach (var (link, j) in (column.Links ?? []).Select((x, j) => (x, j)))
                yield return ($"chrome.footer.columns[{i}].links[{j}].label", link.Label, MaxShort, true);
        }

        var hero = content.Hero;
        yield return ("hero.eyebrow", hero?.Eyebrow, MaxShort, true);
        yield return ("hero.titleLead", hero?.TitleLead, MaxTitle, true);
        yield return ("hero.titleHighlight", hero?.TitleHighlight, MaxShort, true);
        yield return ("hero.titleTail", hero?.TitleTail, MaxShort, false);
        yield return ("hero.subtitle", hero?.Subtitle, MaxLong, true);
        foreach (var (badge, i) in (hero?.Badges ?? []).Select((x, i) => (x, i)))
            yield return ($"hero.badges[{i}].text", badge.Text, MaxShort, true);

        var search = hero?.Search;
        yield return ("hero.search.subjectLabel", search?.SubjectLabel, MaxShort, true);
        yield return ("hero.search.subjectPlaceholder", search?.SubjectPlaceholder, MaxShort, true);
        yield return ("hero.search.subjectDefault", search?.SubjectDefault, MaxShort, true);
        yield return ("hero.search.levelLabel", search?.LevelLabel, MaxShort, true);
        yield return ("hero.search.availabilityLabel", search?.AvailabilityLabel, MaxShort, true);
        yield return ("hero.search.frequentLabel", search?.FrequentLabel, MaxShort, true);
        yield return ("hero.search.submitLabel", search?.SubmitLabel, MaxShort, true);
        foreach (var (option, i) in (search?.LevelOptions ?? []).Select((x, i) => (x, i)))
            yield return ($"hero.search.levelOptions[{i}]", option, MaxShort, true);
        foreach (var (option, i) in (search?.AvailabilityOptions ?? []).Select((x, i) => (x, i)))
            yield return ($"hero.search.availabilityOptions[{i}]", option, MaxShort, true);
        foreach (var (tag, i) in (search?.FrequentTags ?? []).Select((x, i) => (x, i)))
            yield return ($"hero.search.frequentTags[{i}]", tag, MaxShort, true);

        var showcase = hero?.Showcase;
        yield return ("hero.showcase.liveLabel", showcase?.LiveLabel, MaxShort, true);
        yield return ("hero.showcase.sessionEyebrow", showcase?.SessionEyebrow, MaxShort, true);
        yield return ("hero.showcase.sessionTitle", showcase?.SessionTitle, MaxShort, true);
        yield return ("hero.showcase.ratingValue", showcase?.RatingValue, MaxShort, true);
        yield return ("hero.showcase.ratingCaption", showcase?.RatingCaption, MaxShort, true);
        yield return ("hero.showcase.instantTitle", showcase?.InstantTitle, MaxShort, true);
        yield return ("hero.showcase.instantSubtitle", showcase?.InstantSubtitle, MaxShort, true);

        var trust = content.TrustStrip;
        yield return ("trustStrip.eyebrow", trust?.Eyebrow, MaxShort, true);
        yield return ("trustStrip.title", trust?.Title, MaxTitle, true);
        foreach (var (item, i) in (trust?.Institutions ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"trustStrip.institutions[{i}].acronym", item.Acronym, MaxShort, true);
            yield return ($"trustStrip.institutions[{i}].name", item.Name, MaxShort, true);
        }

        var rigor = content.Rigor;
        yield return ("rigor.eyebrow", rigor?.Eyebrow, MaxShort, true);
        yield return ("rigor.title", rigor?.Title, MaxTitle, true);
        yield return ("rigor.subtitle", rigor?.Subtitle, MaxLong, true);
        foreach (var (pillar, i) in (rigor?.Pillars ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"rigor.pillars[{i}].title", pillar.Title, MaxTitle, true);
            yield return ($"rigor.pillars[{i}].badge", pillar.Badge, MaxShort, false);
            yield return ($"rigor.pillars[{i}].description", pillar.Description, MaxLong, true);
            yield return ($"rigor.pillars[{i}].footerLabel", pillar.FooterLabel, MaxShort, true);
        }

        var disciplines = content.Disciplines;
        yield return ("disciplines.eyebrow", disciplines?.Eyebrow, MaxShort, true);
        yield return ("disciplines.title", disciplines?.Title, MaxTitle, true);
        yield return ("disciplines.linkLabel", disciplines?.LinkLabel, MaxShort, true);
        foreach (var (card, i) in (disciplines?.Cards ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"disciplines.cards[{i}].countLabel", card.CountLabel, MaxShort, true);
            yield return ($"disciplines.cards[{i}].title", card.Title, MaxTitle, true);
            yield return ($"disciplines.cards[{i}].description", card.Description, MaxLong, true);
            yield return ($"disciplines.cards[{i}].footerLabel", card.FooterLabel, MaxShort, false);
            foreach (var (tag, j) in (card.Tags ?? []).Select((x, j) => (x, j)))
                yield return ($"disciplines.cards[{i}].tags[{j}]", tag, MaxShort, true);
        }

        var mentors = content.Mentors;
        yield return ("mentors.eyebrow", mentors?.Eyebrow, MaxShort, true);
        yield return ("mentors.title", mentors?.Title, MaxTitle, true);
        yield return ("mentors.countTemplate", mentors?.CountTemplate, MaxShort, true);
        yield return ("mentors.fallbackCountLabel", mentors?.FallbackCountLabel, MaxShort, true);
        yield return ("mentors.emptyText", mentors?.EmptyText, MaxShort, true);
        yield return ("mentors.errorText", mentors?.ErrorText, MaxShort, true);
        yield return ("mentors.errorCtaLabel", mentors?.ErrorCtaLabel, MaxShort, true);
        yield return ("mentors.cardCtaLabel", mentors?.CardCtaLabel, MaxShort, true);
        yield return ("mentors.nextSlotLabel", mentors?.NextSlotLabel, MaxShort, true);
        yield return ("mentors.nextSlotFallback", mentors?.NextSlotFallback, MaxShort, true);

        var steps = content.Steps;
        yield return ("steps.eyebrow", steps?.Eyebrow, MaxShort, true);
        yield return ("steps.title", steps?.Title, MaxTitle, true);
        yield return ("steps.subtitle", steps?.Subtitle, MaxLong, true);
        foreach (var (step, i) in (steps?.Items ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"steps.items[{i}].title", step.Title, MaxTitle, true);
            yield return ($"steps.items[{i}].description", step.Description, MaxLong, true);
            yield return ($"steps.items[{i}].footnote", step.Footnote, MaxShort, true);
        }

        var testimonials = content.Testimonials;
        yield return ("testimonials.eyebrow", testimonials?.Eyebrow, MaxShort, true);
        yield return ("testimonials.title", testimonials?.Title, MaxTitle, true);
        yield return ("testimonials.subtitle", testimonials?.Subtitle, MaxLong, true);
        foreach (var (item, i) in (testimonials?.Items ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"testimonials.items[{i}].quote", item.Quote, MaxLong, true);
            yield return ($"testimonials.items[{i}].name", item.Name, MaxShort, true);
            yield return ($"testimonials.items[{i}].context", item.Context, MaxShort, true);
            yield return ($"testimonials.items[{i}].initials", item.Initials, MaxInitials, true);
        }

        var cta = content.TutorCta;
        yield return ("tutorCta.badge", cta?.Badge, MaxShort, true);
        yield return ("tutorCta.title", cta?.Title, MaxTitle, true);
        yield return ("tutorCta.description", cta?.Description, MaxLong, true);
        yield return ("tutorCta.primaryLabel", cta?.PrimaryLabel, MaxShort, true);
        yield return ("tutorCta.secondaryLabel", cta?.SecondaryLabel, MaxShort, true);
        yield return ("tutorCta.statLabel", cta?.StatLabel, MaxShort, true);
        yield return ("tutorCta.statValue", cta?.StatValue, MaxShort, true);
        yield return ("tutorCta.statNote", cta?.StatNote, MaxShort, true);
        yield return ("tutorCta.approvalTitle", cta?.ApprovalTitle, MaxShort, true);
        yield return ("tutorCta.approvalNote", cta?.ApprovalNote, MaxShort, true);
        foreach (var (pro, i) in (cta?.Pros ?? []).Select((x, i) => (x, i)))
            yield return ($"tutorCta.pros[{i}]", pro, MaxShort, true);

        var faq = content.Faq;
        yield return ("faq.eyebrow", faq?.Eyebrow, MaxShort, true);
        yield return ("faq.title", faq?.Title, MaxTitle, true);
        foreach (var (item, i) in (faq?.Items ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"faq.items[{i}].question", item.Question, MaxTitle, true);
            yield return ($"faq.items[{i}].answer", item.Answer, MaxLong, true);
        }

        var finalCta = content.FinalCta;
        yield return ("finalCta.title", finalCta?.Title, MaxTitle, true);
        yield return ("finalCta.description", finalCta?.Description, MaxLong, true);
        yield return ("finalCta.primaryLabel", finalCta?.PrimaryLabel, MaxShort, true);
        yield return ("finalCta.secondaryLabel", finalCta?.SecondaryLabel, MaxShort, true);

        var postular = content.Postular;
        yield return ("postular.badge", postular?.Badge, MaxShort, true);
        yield return ("postular.title", postular?.Title, MaxTitle, true);
        yield return ("postular.description", postular?.Description, MaxLong, true);
        foreach (var (perk, i) in (postular?.Perks ?? []).Select((x, i) => (x, i)))
            yield return ($"postular.perks[{i}].text", perk.Text, MaxShort, true);

        foreach (var tuple in PageTexts("legal.terms", content.Legal?.Terms)) yield return tuple;
        foreach (var tuple in PageTexts("legal.privacy", content.Legal?.Privacy)) yield return tuple;

        var help = content.Help;
        yield return ("help.title", help?.Title, MaxTitle, true);
        yield return ("help.intro", help?.Intro, MaxLong, true);
        yield return ("help.contactTitle", help?.ContactTitle, MaxTitle, true);
        yield return ("help.contactDescription", help?.ContactDescription, MaxLong, true);
        foreach (var (item, i) in (help?.Items ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"help.items[{i}].question", item.Question, MaxTitle, true);
            yield return ($"help.items[{i}].answer", item.Answer, MaxLong, true);
        }
    }

    /// <summary>Textos de una página legal, con la ruta del campo como prefijo.</summary>
    private static IEnumerable<(string Path, string? Text, int Max, bool Required)> PageTexts(
        string prefix, LandingLegalPageDto? page)
    {
        yield return ($"{prefix}.title", page?.Title, MaxTitle, true);

        foreach (var (section, i) in (page?.Sections ?? []).Select((x, i) => (x, i)))
        {
            yield return ($"{prefix}.sections[{i}].heading", section.Heading, MaxTitle, true);

            foreach (var (paragraph, j) in (section.Paragraphs ?? []).Select((x, j) => (x, j)))
                yield return ($"{prefix}.sections[{i}].paragraphs[{j}]", paragraph, MaxLegalParagraph, true);

            foreach (var (bullet, j) in (section.Bullets ?? []).Select((x, j) => (x, j)))
            {
                yield return ($"{prefix}.sections[{i}].bullets[{j}].label", bullet.Label, MaxShort, true);
                yield return ($"{prefix}.sections[{i}].bullets[{j}].text", bullet.Text, MaxLegalParagraph, true);
            }
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────

    private static bool InRange(int? count, int min, int max) =>
        count is int value && value >= min && value <= max;

    /// <summary>Los enlaces solo pueden ser internos (<c>/ruta</c>) o anclas (<c>#seccion</c>).</summary>
    private static void EnsureHrefs(
        ValidationContext<LandingContentDto> ctx, string property, IEnumerable<string?>? hrefs)
    {
        foreach (var href in hrefs ?? [])
        {
            if (string.IsNullOrWhiteSpace(href)) continue;

            var internalLink = href.StartsWith('/') || href.StartsWith('#');
            if (!internalLink || href.Contains("://", StringComparison.Ordinal) || href.Length > MaxUrl)
            {
                Fail(ctx, property, LandingContentErrors.InvalidHref,
                    "Los enlaces deben ser rutas internas («/tutores») o anclas («#disciplinas»).");
                return;
            }
        }
    }

    /// <summary>
    /// Enlaces de navegación (menú y pie): además de rutas internas y anclas
    /// admiten URLs absolutas <c>http(s)</c>, para enlazar redes sociales,
    /// documentación externa o el blog.
    ///
    /// Se rechaza cualquier otro esquema (<c>javascript:</c>, <c>data:</c>,
    /// <c>mailto:</c>…) y las URLs protocol-relative (<c>//host</c>), que heredan
    /// el esquema de la página y son un vector clásico de open redirect.
    /// </summary>
    private static void EnsureHrefsAllowExternal(
        ValidationContext<LandingContentDto> ctx, string property, IEnumerable<string?>? hrefs)
    {
        foreach (var href in hrefs ?? [])
        {
            if (string.IsNullOrWhiteSpace(href)) continue;

            if (href.Length > MaxUrl || !IsAllowedNavHref(href))
            {
                Fail(ctx, property, LandingContentErrors.InvalidHref,
                    "Los enlaces deben ser rutas internas («/tutores»), anclas («#disciplinas») o URLs https://…");
                return;
            }
        }
    }

    /// <summary>Ruta interna, ancla de la portada o URL absoluta http/https.</summary>
    private static bool IsAllowedNavHref(string href)
    {
        if (href.StartsWith('#')) return true;

        // «//host» es protocol-relative: empieza por «/» pero no es una ruta interna.
        if (href.StartsWith("//", StringComparison.Ordinal)) return false;
        if (href.StartsWith('/')) return !href.Contains("://", StringComparison.Ordinal);

        return href.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || href.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Imagen del recuadro del hero: vacía (sin imagen), ruta del almacenamiento
    /// o URL absoluta http(s). Cualquier otro esquema se rechaza antes de
    /// persistirlo, porque el valor acaba en un <c>src</c> del navegador.
    ///
    /// La ruta que devuelve <see cref="Interfaces.IFileStorage.SaveLandingImageAsync"/>
    /// es <c>{ownerId:N}/landing/{archivo}</c>: **sin barra inicial**, por eso no
    /// puede validarse con <see cref="IsAllowedNavHref"/> (que exige «/», «#» o
    /// http). Ese desajuste hacía que una imagen recién subida se rechazara al
    /// guardar con el mensaje de «URL».
    /// </summary>
    private static void EnsureLandingImage(
        ValidationContext<LandingContentDto> ctx, string property, string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return;

        if (imagePath.Length > MaxUrl || !IsAllowedImagePath(imagePath))
        {
            Fail(ctx, property, LandingContentErrors.InvalidHref,
                "La imagen debe subirse desde un archivo (JPEG, PNG o WebP) o ser una URL https://…");
        }
    }

    /// <summary>URL absoluta http(s), ruta interna o ruta de storage de la categoría <c>landing</c>.</summary>
    private static bool IsAllowedImagePath(string imagePath)
    {
        if (imagePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || imagePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            return true;

        // Ruta interna servida por el propio sitio.
        if (imagePath.StartsWith('/'))
            return !imagePath.StartsWith("//", StringComparison.Ordinal)
                && !imagePath.Contains("://", StringComparison.Ordinal);

        // Ruta relativa del storage: {ownerId:N}/landing/{archivo}.{ext}
        var segments = imagePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 3
            && segments[0].Length == 32
            && segments[0].All(char.IsAsciiHexDigit)
            && segments[1] == LandingImageService.Category;
    }

    private static void FailCount(ValidationContext<LandingContentDto> ctx, string property, string message) =>
        Fail(ctx, property, LandingContentErrors.InvalidCount, message);

    private static void Fail(
        ValidationContext<LandingContentDto> ctx, string property, string errorCode, string message) =>
        ctx.AddFailure(new ValidationFailure(property, message) { ErrorCode = errorCode });
}
