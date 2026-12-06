using AuraLearn.Api.Middleware;
using Microsoft.AspNetCore.Diagnostics;

namespace AuraLearn.Api.Errors;

/// <summary>
/// Manejo global de excepciones no controladas.
///
/// Sin este handler, en Production una excepción llegaba al cliente como un 500
/// con body vacío: el usuario veía "Error 500" y en el log no había forma de
/// correlacionar la petición concreta. Aquí se registra el stack completo y se
/// devuelve el contrato de error del repo (<c>{ error, traceId }</c>) — NO el
/// <c>ProblemDetails</c> por defecto, porque <c>web/lib/api.ts</c> y la app Flutter
/// ya parsean <c>{ error }</c> y cambiar el shape rompería ambos clientes.
///
/// El <c>traceId</c> es el mismo <c>X-Request-Id</c> que emite
/// <c>RequestContextMiddleware</c>, así el usuario puede reportarlo y encontrar
/// la petición exacta en el log.
/// </summary>
public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    /// <summary>Cabecera de correlación compartida con el middleware de requests.</summary>
    public const string RequestIdHeader = "X-Request-Id";

    /// <summary>Código de negocio estable para errores no controlados.</summary>
    public const string ErrorCode = "INTERNAL_ERROR";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Cancelación del cliente (navegación, timeout): no es un fallo del
        // servidor y no debe llenar el log de errores ni devolver 500.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(
                "Petición cancelada por el cliente: {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
            return true;
        }

        var traceId = httpContext.GetRequestId();

        logger.LogError(
            exception,
            "Excepción no controlada en {Method} {Path} (traceId {TraceId})",
            httpContext.Request.Method,
            httpContext.Request.Path,
            traceId);

        if (httpContext.Response.HasStarted)
        {
            // Ya se enviaron cabeceras: no se puede reescribir la respuesta.
            // Se deja que la conexión se corte y solo se registra.
            return true;
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json";

        // En Development se expone el mensaje para no depurar a ciegas; en
        // Production nunca (podría filtrar detalles internos o de infraestructura).
        var message = environment.IsDevelopment()
            ? $"{exception.GetType().Name}: {exception.Message}"
            : "Error interno del servidor. Reporta el traceId si el problema persiste.";

        await httpContext.Response.WriteAsJsonAsync(
            new { error = ErrorCode, message, traceId },
            cancellationToken);

        return true;
    }
}
