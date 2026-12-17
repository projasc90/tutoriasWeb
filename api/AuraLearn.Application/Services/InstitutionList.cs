namespace AuraLearn.Application.Services;

/// <summary>
/// Normalización y validación de los centros educativos de un tutor.
///
/// <para>
/// El tutor puede declarar hasta 5 centros (colegio y/o universidad). La lista
/// viaja como <c>institutions</c> y, por compatibilidad con clientes antiguos
/// (app Flutter), también se acepta el campo heredado <c>institution</c> con un
/// solo valor. Esta clase es la única regla: la usan el alta, el perfil y el
/// panel Admin.
/// </para>
/// </summary>
public static class InstitutionList
{
    /// <summary>Máximo de centros educativos por tutor.</summary>
    public const int MaxItems = 5;

    public const int MinLength = 2;
    public const int MaxLength = 100;

    /// <summary>
    /// Lista canónica: recorta espacios, descarta vacíos y quita duplicados sin
    /// distinguir mayúsculas. Si <paramref name="institutions"/> trae valores se
    /// usa esa lista; si no, se cae al campo heredado <paramref name="institution"/>.
    /// </summary>
    public static List<string> Resolve(string? institution, IEnumerable<string?>? institutions)
       {
        var source = institutions?.ToList();
        if (source is { Count: > 0 })
            return Normalize(source);

        return string.IsNullOrWhiteSpace(institution)
            ? []
            : Normalize([institution]);
    }

    /// <summary>Recorta, descarta vacíos y quita duplicados sin distinguir mayúsculas.</summary>
    public static List<string> Normalize(IEnumerable<string?>? values) =>
        (values ?? [])
            .Select(value => value?.Trim() ?? string.Empty)
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Entre 1 y 5 elementos.</summary>
    public static bool IsValidCount(IReadOnlyCollection<string>? values) =>
        values is { Count: >= 1 and <= MaxItems };

    /// <summary>Cada centro debe tener entre 2 y 100 caracteres.</summary>
    public static bool AreValidLengths(IEnumerable<string>? values) =>
        values is not null && values.All(value => value.Length is >= MinLength and <= MaxLength);

    /// <summary>Valida la forma del request (lista resuelta y normalizada).</summary>
    public static bool IsValid(string? institution, IEnumerable<string?>? institutions)
    {
        var resolved = Resolve(institution, institutions);
        return IsValidCount(resolved) && AreValidLengths(resolved);
    }
}
