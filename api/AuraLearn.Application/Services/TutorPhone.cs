namespace AuraLearn.Application.Services;

/// <summary>
/// Normalización y validación del teléfono de contacto/SINPE del tutor.
///
/// El giro de liquidaciones se hace por SINPE Móvil, así que el número es un dato
/// operativo, no decorativo: se admiten las formas en que la gente lo escribe
/// («8888-1234», «8888 1234», «+50688881234») pero se guarda **solo el número
/// nacional de 8 dígitos**, que es el formato que exige el pase.
///
/// Vive en un único lugar porque lo usan el alta (<c>SubmitTutorApplicationValidator</c>),
/// la edición del perfil (<c>UpdateTutorProfileValidator</c>) y los servicios que
/// persisten el valor; tres copias de la regla terminan divergiendo.
/// </summary>
public static class TutorPhone
{
    /// <summary>Dígitos de un número de Costa Rica (sin código de país).</summary>
    public const int Digits = 8;

    /// <summary>
    /// Deja solo los dígitos. Además descarta el prefijo internacional de Costa Rica
    /// (<c>506</c>) cuando viene pegado: «+506 8888 1234» debe guardarse como
    /// «88881234» y no como un número de 11 dígitos.
    /// </summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 0) return null;

        if (digits.Length == Digits + 3 && digits.StartsWith("506", StringComparison.Ordinal))
            digits = digits[3..];

        return digits;
    }

    /// <summary>True si el valor (ya normalizado o no) es un número nacional válido.</summary>
    public static bool IsValid(string? value)
    {
        var normalized = Normalize(value);
        return normalized is { Length: Digits };
    }
}
