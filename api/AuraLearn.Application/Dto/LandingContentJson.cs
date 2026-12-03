using System.Text.Json;

namespace AuraLearn.Application.Dto;

/// <summary>
/// Serialización del contenido de la landing. El contrato es camelCase (el
/// default web de ASP.NET Core) para que el JSON guardado en BD sea exactamente
/// el que consume <c>web/</c>.
/// </summary>
public static class LandingContentJson
{
    /// <summary>Opciones compartidas por lectura, escritura y respuesta HTTP.</summary>
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    /// <summary>Serializa el documento tal como se persiste en la fila singleton.</summary>
    public static string Serialize(LandingContentDto content) =>
        JsonSerializer.Serialize(content, Options);

    /// <summary>Deserializa el documento; devuelve null si el JSON está corrupto.</summary>
    public static LandingContentDto? TryDeserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            return JsonSerializer.Deserialize<LandingContentDto>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Contenido actual por defecto (los textos que estaban hardcodeados), con
    /// la marca de tiempo indicada.
    /// </summary>
    public static LandingContentDto Defaults(DateTime updatedAt)
    {
        var defaults = TryDeserialize(LandingContentDefaults.SeedJson)
            ?? throw new InvalidOperationException(
                "LandingContentDefaults.SeedJson no deserializa al contrato LandingContentDto.");

        return defaults with { UpdatedAt = updatedAt };
    }
}
