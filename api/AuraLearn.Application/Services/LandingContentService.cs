using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Domain.Entities;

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
        var validation = validator.Validate(WithBlanks(request));
        if (!validation.IsValid)
        {
            var failure = validation.Errors[0];
            return LandingContentResult.Invalid(
                failure.ErrorCode ?? LandingContentErrors.Invalid, failure.ErrorMessage);
        }

        var now = DateTime.UtcNow;
        var content = WithBlanks(request) with { UpdatedAt = now };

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

    /// <summary>
    /// Rellena los nodos añadidos después del primer guardado. Un documento en
    /// BD que aún no tenga <c>postular</c> (o futuros nodos opcionales) hereda el
    /// contenido por defecto en vez de viajar como <c>null</c> al editor.
    /// </summary>
    private static LandingContentDto WithBlanks(LandingContentDto content) =>
        content.Postular is null
            ? content with { Postular = LandingContentJson.Defaults(DateTime.MinValue).Postular }
            : content;
}

/// <summary>Resultado tipado de la edición del contenido de la landing.</summary>
public record LandingContentResult(
    bool IsInvalid,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    LandingContentDto? Value = null)
{
    public static LandingContentResult Ok(LandingContentDto value) => new(false, null, null, value);

    public static LandingContentResult Invalid(string? code = null, string? message = null) =>
        new(true, code ?? LandingContentErrors.Invalid, message ?? "Contenido de la landing inválido.");
}
