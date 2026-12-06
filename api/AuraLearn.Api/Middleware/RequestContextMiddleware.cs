namespace AuraLearn.Api.Middleware;

/// <summary>
/// Correlación de peticiones y logging estructurado base.
///
/// Genera (o reutiliza) un <c>X-Request-Id</c> por petición, lo devuelve en la
/// respuesta y abre un <c>ILogger</c> scope con los campos que hacen falta para
/// reconstruir una sesión de depuración: id, método, ruta, status y duración.
/// Con <c>Logging:Console:FormatterName=json</c>, esos campos salen como
/// propiedades JSON en cada línea de log, sin necesidad de Serilog.
///
/// El id también viaja al handler de excepciones (<see cref="Errors.ApiExceptionHandler"/>),
/// así el usuario puede reportar un <c>traceId</c> y encontrarlo aquí.
/// </summary>
public sealed class RequestContextMiddleware(RequestDelegate next, ILogger<RequestContextMiddleware> logger)
{
    /// <summary>Cabecera estándar de correlación.</summary>
    public const string HeaderName = "X-Request-Id";

    private const int MaxIncomingIdLength = 128;

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = ResolveRequestId(context);

        context.Items[RequestIdKey] = requestId;
        context.TraceIdentifier = requestId;

        // Se asigna antes de llamar al pipeline: si un middleware posterior usa
        // Response.OnStarting u obtiene excepción, la cabecera ya está puesta.
        context.Response.Headers[HeaderName] = requestId;

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["requestId"] = requestId,
            ["method"] = context.Request.Method,
            ["path"] = context.Request.Path.Value,
        });

        var startedAt = System.Diagnostics.Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMs = System.Diagnostics.Stopwatch
                .GetElapsedTime(startedAt)
                .TotalMilliseconds;

            // Un 5xx se registra como error; el resto como información. El
            // handler de excepciones ya logueó el stack cuando aplica.
            if (context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    "{Method} {Path} → {StatusCode} en {ElapsedMs:F1} ms",
                    context.Request.Method,
                    context.Request.Path.Value,
                    context.Response.StatusCode,
                    elapsedMs);
            }
            else
            {
                logger.LogInformation(
                    "{Method} {Path} → {StatusCode} en {ElapsedMs:F1} ms",
                    context.Request.Method,
                    context.Request.Path.Value,
                    context.Response.StatusCode,
                    elapsedMs);
            }
        }
    }

    /// <summary>
    /// Clave en <c>HttpContext.Items</c> donde se publica el id para que otros
    /// componentes (handler de excepciones, endpoints) lo lean.
    /// </summary>
    public const string RequestIdKey = "auralearn.request_id";

    private static string ResolveRequestId(HttpContext context)
    {
        // Si un proxy/edge ya envió un id, se respeta (permite correlacionar
        // logs entre capas). Se recorta y se validan caracteres para que un
        // header malicioso no inyecte saltos de línea en el log.
        if (context.Request.Headers.TryGetValue(HeaderName, out var incoming))
        {
            var candidate = incoming.ToString().Trim();
            if (candidate.Length is > 0 and <= MaxIncomingIdLength && IsSafe(candidate))
                return candidate;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static bool IsSafe(string value) =>
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
