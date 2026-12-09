namespace AuraLearn.Application.Dto;

/// <summary>
/// Paso del bloque «Enfoque pedagógico» del perfil público: un título corto y su
/// descripción. El tutor configura hasta 3.
/// </summary>
public record TutorApproachItemDto(string Title, string Description);

/// <summary>
/// Conversión entre el contrato tipado (<see cref="TutorApproachItemDto"/>) y la
/// columna <c>tutors.approach_items</c> (<c>text[]</c>, igual que <c>subjects</c>).
///
/// <para>
/// Cada elemento se guarda como <c>Título|Descripción</c>. Se parte por el
/// <b>primer</b> separador, así una descripción puede contener «|» sin romper
/// nada; el título no puede contenerlo (se valida en el servicio).
/// </para>
/// </summary>
public static class ApproachItemsCodec
{
    /// <summary>Carácter que separa título y descripción en la columna.</summary>
    public const char Separator = '|';

    /// <summary>Máximo de pasos que el tutor puede configurar.</summary>
    public const int MaxItems = 3;

    /// <summary>Longitud máxima del título de un paso.</summary>
    public const int MaxTitleLength = 60;

    /// <summary>Longitud máxima de la descripción de un paso.</summary>
    public const int MaxDescriptionLength = 240;

    /// <summary>Serializa los pasos para persistirlos (descarta items vacíos).</summary>
    public static List<string> Encode(IReadOnlyList<TutorApproachItemDto>? items) =>
        (items ?? [])
            .Where(i => !string.IsNullOrWhiteSpace(i.Title))
            .Take(MaxItems)
            .Select(i => $"{i.Title.Trim()}{Separator}{i.Description?.Trim() ?? string.Empty}")
            .ToList();

    /// <summary>
    /// Deserializa la columna al contrato. Tolerante: un elemento sin separador se
    /// interpreta como título con descripción vacía.
    /// </summary>
    public static IReadOnlyList<TutorApproachItemDto> Decode(IReadOnlyList<string>? stored)
    {
        if (stored is null || stored.Count == 0) return [];

        var items = new List<TutorApproachItemDto>(Math.Min(stored.Count, MaxItems));
        foreach (var raw in stored.Take(MaxItems))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;

            var index = raw.IndexOf(Separator);
            items.Add(index < 0
                ? new TutorApproachItemDto(raw.Trim(), string.Empty)
                : new TutorApproachItemDto(
                    raw[..index].Trim(),
                    raw[(index + 1)..].Trim()));
        }

        return items;
    }
}
