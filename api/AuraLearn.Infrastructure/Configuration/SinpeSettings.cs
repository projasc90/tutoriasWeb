namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Número SINPE Móvil receptor que se publica al estudiante en
/// <c>paymentInfo.receptorPhone</c> al crear una reserva.
///
/// Antes este valor tenía un default de fábrica (<c>"88888888"</c>) en
/// <c>Program.cs</c>. El problema no era el default en sí, sino que un despliegue
/// al que le faltara <c>Sinpe__ReceptorPhone</c> arrancaba igual y publicaba un
/// número de prueba: el estudiante pagaba a una cuenta que no existe y el
/// comprobante se rechazaba sin explicar por qué. Al centralizarlo, fuera de
/// Development el arranque falla si el número no está configurado.
/// </summary>
public sealed record SinpeSettings(string ReceptorPhone)
{
    /// <summary>Variable de entorno / clave de configuración esperada.</summary>
    public const string ReceptorPhoneVariable = "Sinpe:ReceptorPhone";

    /// <summary>Número de prueba que usan los entornos locales.</summary>
    public const string PlaceholderPhone = "88888888";

    /// <summary>
    /// Resuelve el número receptor desde <c>Sinpe:ReceptorPhone</c>.
    /// <paramref name="read"/> abstrae el lector de configuración para poder
    /// probarlo sin arrancar la aplicación.
    /// </summary>
    /// <param name="isDevelopment">
    /// En Development y sin variable se usa <see cref="PlaceholderPhone"/> para
    /// no obligar a cada dev a configurar un número real.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Fuera de Development falta el número, está vacío o no es un número de
    /// 8 dígitos (formato SINPE Móvil de Costa Rica).
    /// </exception>
    public static SinpeSettings Resolve(Func<string, string?> read, bool isDevelopment)
    {
        ArgumentNullException.ThrowIfNull(read);

        var raw = read(ReceptorPhoneVariable)?.Trim();

        if (string.IsNullOrWhiteSpace(raw))
        {
            if (isDevelopment)
                return new SinpeSettings(PlaceholderPhone);

            throw new InvalidOperationException(
                $"{ReceptorPhoneVariable} no configurado. Define la variable " +
                "Sinpe__ReceptorPhone con el número SINPE Móvil real; sin él la API " +
                "publicaría un número de prueba a los estudiantes.");
        }

        // SINPE Móvil usa el formato local de 8 dígitos. Se aceptan espacios y
        // guiones al escribir la variable, pero se normaliza a dígitos.
        var digits = new string(raw.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length != 8)
            throw new InvalidOperationException(
                $"{ReceptorPhoneVariable}='{raw}' no es un número SINPE válido " +
                "(se esperan 8 dígitos, p. ej. 88888888).");

        return new SinpeSettings(digits);
    }
}
