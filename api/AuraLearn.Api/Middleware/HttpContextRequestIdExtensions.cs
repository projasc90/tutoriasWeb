namespace AuraLearn.Api.Middleware;

/// <summary>
/// Acceso al identificador de correlación de la petición actual.
/// </summary>
public static class HttpContextRequestIdExtensions
{
    /// <summary>
    /// Devuelve el <c>X-Request-Id</c> de la petición. Si
    /// <see cref="RequestContextMiddleware"/> aún no lo publicó (p. ej. en tests
    /// unitarios o si el middleware se quitó), cae a <c>TraceIdentifier</c>, que
    /// sigue siendo un valor único correlacionable.
    /// </summary>
    public static string GetRequestId(this HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Items.TryGetValue(RequestContextMiddleware.RequestIdKey, out var value)
            && value is string requestId
            && requestId.Length > 0)
        {
            return requestId;
        }

        return context.TraceIdentifier;
    }
}
