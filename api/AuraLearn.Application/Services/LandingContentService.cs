using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;
using System.Text.Json;

namespace AuraLearn.Application.Services;

/// <summary>
/// Caso de uso del contenido de la landing (fila única).
///
/// <para>
/// Lectura: si la fila no existe (o su JSON está corrupto) devuelve el contenido
/// por defecto, que son exactamente los textos que estaban hardcodeados. Así la
/// portada nunca queda vacía y el Admin parte de una base editable.
/// </para>
/// <para>
/// Escritura: exclusiva del Admin, validada con <see cref="LandingContentValidator"/>.
/// La marca de tiempo la pone el servidor (se ignora la que envíe el cliente).
/// </para>
/// </summary>
public class LandingContentService(
    ILandingContentRepository repository,
    LandingContentValidator validator)
{
    /// <summary>Contenido vigente (defaults si el Admin aún no guardó nada).</summary>
    public async Task<LandingContentDto> GetAsync(CancellationToken ct)
    {
        var row = await repository.GetAsync(ct);
        if (row is null) return LandingContentJson.Defaults(DateTime.MinValue);

        var content = LandingContentJson.TryDeserialize(row.Content);
        return content is null
            ? LandingContentJson.Defaults(DateTime.MinValue)
            : WithBlanks(content) with { UpdatedAt = row.UpdatedAt };
    }

    /// <summary>Guarda el contenido completo (upsert de la fila única) con auditoría del Admin.</summary>
    public async Task<LandingContentResult> UpdateAsync(
        LandingContentDto request, Guid adminUserId, CancellationToken ct)
    {
        var normalized = WithBlanks(request);

        var validation = validator.Validate(normalized);
        if (!validation.IsValid)
        {
            return LandingContentResult.Invalid(validation.Errors
                .Select(error => new LandingFieldError(
                    error.PropertyName,
                    error.ErrorCode ?? LandingContentErrors.Invalid,
                    error.ErrorMessage))
                .ToList());
        }

        var now = DateTime.UtcNow;

        // La fecha de cada página legal la sella el servidor y solo avanza cuando
        // ESA página cambia: guardar el hero no debe reescribir la fecha de los
        // términos (un documento legal con fecha de hoy sin cambios reales es una
        // afirmación falsa). El cliente nunca decide la fecha.
        var previous = await repository.GetAsync(ct);
        var baseline = previous is null
            ? LandingContentJson.Defaults(DateTime.MinValue)
            : WithBlanks(LandingContentJson.TryDeserialize(previous.Content)
                ?? LandingContentJson.Defaults(DateTime.MinValue));

        var content = normalized with
        {
            UpdatedAt = now,
            Legal = StampLegal(normalized.Legal!, baseline.Legal, now),
        };

        await repository.UpsertAsync(
            new LandingSettings
            {
                Id = LandingSettings.SingletonId,
                Content = LandingContentJson.Serialize(content),
                UpdatedAt = now,
                UpdatedByUserId = adminUserId,
            },
            ct);

        return LandingContentResult.Ok(content);
    }

    /// <summary>Conserva la fecha si la página no cambió; la avanza si cambió.</summary>
    private static LandingLegalDto StampLegal(
        LandingLegalDto legal, LandingLegalDto? baseline, DateTime now) =>
        new(
            StampPage(legal.Terms, baseline?.Terms, now),
            StampPage(legal.Privacy, baseline?.Privacy, now));

    private static LandingLegalPageDto StampPage(
        LandingLegalPageDto page, LandingLegalPageDto? baseline, DateTime now)
    {
        var unchanged = baseline is not null && SamePageContent(page, baseline);
        return page with { UpdatedAt = unchanged ? baseline!.UpdatedAt : now };
    }

    /// <summary>
    /// Compara dos páginas ignorando <c>UpdatedAt</c> (que es justo lo que se
    /// decide con el resultado). Se serializa con las mismas opciones que se
    /// persiste, para que la comparación y el almacenamiento no puedan divergir.
    /// </summary>
    private static bool SamePageContent(LandingLegalPageDto a, LandingLegalPageDto b) =>
        JsonSerializer.Serialize(a with { UpdatedAt = default }, LandingContentJson.Options)
        == JsonSerializer.Serialize(b with { UpdatedAt = default }, LandingContentJson.Options);

    /// <summary>
    /// Rellena los campos añadidos después del primer guardado, para que un
    /// documento antiguo no llegue al editor con <c>null</c> en valores que la
    /// UI trata como booleanos.
    ///
    /// <para>
    /// Es el único punto de compatibilidad hacia atrás: los records usan
    /// parámetros opcionales y aquí se resuelven sus valores por defecto, así
    /// el seed JSON y los tests existentes siguen siendo válidos sin tocarlos.
    /// </para>
    /// </summary>
    private static LandingContentDto WithBlanks(LandingContentDto content)
    {
        var defaults = LandingContentJson.Defaults(DateTime.MinValue);

        var postular = content.Postular ?? defaults.Postular;
        var chrome = NormalizeChrome(content.Chrome ?? defaults.Chrome);
        var hero = NormalizeHero(content.Hero ?? defaults.Hero, defaults.Hero);

        // Páginas legales y ayuda: mismo criterio que Postular (precedente exacto).
        // El texto vigente está en el seed, así que un documento guardado antes de
        // que existieran estos nodos los hereda sin migración de datos.
        var legal = content.Legal ?? defaults.Legal;
        var help = content.Help ?? defaults.Help;

        return content with { Postular = postular, Chrome = chrome, Hero = hero, Legal = legal, Help = help };
    }

    /// <summary>Resuelve <c>Hidden</c> a <c>false</c> en menú y columnas del pie.</summary>
    private static LandingChromeDto NormalizeChrome(LandingChromeDto chrome)
    {
        var nav = chrome.Nav with
        {
            Items = (chrome.Nav.Items ?? [])
                .Select(item => item with { Hidden = item.Hidden ?? false })
                .ToList(),
        };

        var footer = chrome.Footer with
        {
            Columns = (chrome.Footer.Columns ?? [])
                .Select(column => column with
                {
                    Links = (column.Links ?? [])
                        .Select(link => link with { Hidden = link.Hidden ?? false })
                        .ToList(),
                })
                .ToList(),
        };

        return new LandingChromeDto(nav, footer);
    }

    /// <summary>Resuelve los interruptores del recuadro a <c>true</c>.</summary>
    private static LandingHeroDto NormalizeHero(LandingHeroDto hero, LandingHeroDto fallback)
    {
        if (hero.Showcase is null) return hero with { Showcase = fallback.Showcase };

        var showcase = hero.Showcase with
        {
            ShowLiveLabel = hero.Showcase.ShowLiveLabel ?? true,
            ShowSessionCard = hero.Showcase.ShowSessionCard ?? true,
            // El valor de la calificación ya no vive en el documento: se calcula
            // de las reseñas reales. Aquí solo se decide si se muestra.
            ShowRating = hero.Showcase.ShowRating ?? true,
        };

        return hero with { Showcase = showcase };
    }
}

/// <summary>Resultado tipado de la edición del contenido de la landing.</summary>
/// <param name="Errors">
/// Todas las violaciones, cada una con el campo culpable (<c>chrome.nav.items[2]</c>,
/// <c>hero.showcase.imagePath</c>…). Antes solo se devolvía la primera, así que un
/// error de la imagen se reportaba con el mensaje genérico de enlaces.
/// </param>
public record LandingContentResult(
    bool IsInvalid,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    LandingContentDto? Value = null,
    IReadOnlyList<LandingFieldError>? Errors = null)
{
    public static LandingContentResult Ok(LandingContentDto value) => new(false, null, null, value);

    public static LandingContentResult Invalid(string? code = null, string? message = null) =>
        new(true, code ?? LandingContentErrors.Invalid, message ?? "Contenido de la landing inválido.");

    public static LandingContentResult Invalid(IReadOnlyList<LandingFieldError> errors)
    {
        var first = errors[0];
        return new(true, first.Code, first.Message, null, errors);
    }
}

/// <summary>Una violación de validación con el campo que la provoca.</summary>
public record LandingFieldError(string Property, string Code, string Message);
