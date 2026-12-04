namespace AuraLearn.Infrastructure.Configuration;

/// <summary>
/// Orígenes permitidos por CORS, resueltos y normalizados desde
/// <c>Cors:Origins</c> (variable de entorno <c>Cors__Origins</c>, separada por
/// <c>;</c>).
///
/// Existe por el mismo motivo que <see cref="JwtSettings"/>: una lista escrita a
/// mano en producción falla en silencio. Un origen con <c>/</c> final, un espacio
/// de más o una entrada repetida no rompe el arranque pero hace que el navegador
/// bloquee la petición con un error que no menciona la causa. Al centralizarlo
/// aquí, el valor inválido falla al arrancar y el log dice qué orígenes quedaron.
/// </summary>
public sealed record CorsSettings(IReadOnlyList<string> Origins)
{
    /// <summary>Origen por defecto en Development (frontend de <c>web/</c>).</summary>
    public const string DefaultDevelopmentOrigin = "http://localhost:3000";

    /// <summary>Separador de la variable de entorno <c>Cors__Origins</c>.</summary>
    public const char Separator = ';';

    /// <summary>Sin orígenes: el middleware no emite cabeceras CORS.</summary>
    public bool IsEmpty => Origins.Count == 0;

    /// <summary>
    /// Resuelve la lista desde <c>Cors:Origins</c>. <paramref name="read"/> abstrae
    /// el lector de configuración para poder probarlo sin arrancar la aplicación.
    /// </summary>
    /// <remarks>
    /// Sin la variable: en Development se permite el frontend local; en cualquier
    /// otro entorno la lista queda vacía (nada se permite hasta que se configure),
    /// que es el arreglo seguro: permitir más de lo debido requiere una decisión
    /// explícita y no un default de fábrica.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Alguna entrada no es un origen absoluto <c>http</c>/<c>https</c> sin ruta.
    /// </exception>
    public static CorsSettings Resolve(Func<string, string?> read, bool isDevelopment)
    {
        ArgumentNullException.ThrowIfNull(read);

        var raw = Clean(read("Cors:Origins"));

        if (raw is null)
        {
            return isDevelopment
                ? new CorsSettings([DefaultDevelopmentOrigin])
                : new CorsSettings([]);
        }

        var origins = new List<string>();
        foreach (var part in raw.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var origin = Normalize(part);

            // El mismo origen repetido no aporta y sí confunde al leer el log.
            if (!origins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                origins.Add(origin);
        }

        return new CorsSettings(origins);
    }

    /// <summary>
    /// Un origen válido es <c>scheme://host[:port]</c>: sin ruta, sin query y sin
    /// credenciales embebidas. La barra final se retira porque el navegador envía
    /// el header <c>Origin</c> sin ella y un valor distinto no coincide nunca.
    /// </summary>
    private static string Normalize(string value)
    {
        var trimmed = value.Trim().TrimEnd('/');

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                $"Cors:Origins contiene un origen inválido: '{value}'. " +
                "Usa esquemas absolutos http/https, p. ej. https://tuthoras.study.");
        }

        if (uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            throw new InvalidOperationException(
                $"Cors:Origins debe contener orígenes, no rutas: '{value}'. " +
                "Elimina la ruta (el navegador envía Origin como scheme://host[:port]).");

        if (uri.UserInfo.Length > 0)
            throw new InvalidOperationException(
                $"Cors:Origins no admite credenciales embebidas: '{value}'.");

        return trimmed;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
