using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Pizarra colaborativa dentro de Google Meet (ADR-026/027).
///
/// <para>
/// El API no retransmite trazos: abre la sala (escribiendo el *grant* que leen las
/// reglas del transporte) y persiste el log al cerrar. El dibujo viaja por el
/// proveedor realtime, fuera de este proceso.
/// </para>
///
/// <para>
/// Un usuario que no es partícipe de la reserva recibe <b>404</b>, nunca 403: un 403
/// confirmaría que la reserva existe y a quién pertenece (GOTCHA-034).
/// </para>
/// </summary>
[ApiController]
[Authorize]
public class WhiteboardController(WhiteboardRoomService service) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Abre la sala de una reserva confirmada y devuelve cómo conectarse.</summary>
    [HttpPost("api/whiteboard/rooms")]
    [Authorize(Roles = "Estudiante,Tutor")]
    public async Task<ActionResult<WhiteboardRoomDto>> Create(
        [FromBody] CreateWhiteboardRoomRequest request, CancellationToken ct)
    {
        // `[ApiController]` devuelve un 400 vacío cuando el body no enlaza (campo
        // ausente o con formato inválido). Sin este detalle, el panel solo puede
        // mostrar «no se pudo»: el cliente ve el código pero no la causa.
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                error = "WHITEBOARD_INVALID_REQUEST",
                details = ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .Select(entry => new
                    {
                        field = entry.Key,
                        messages = entry.Value!.Errors.Select(error =>
                            string.IsNullOrWhiteSpace(error.ErrorMessage)
                                ? "valor ausente o con formato inválido"
                                : error.ErrorMessage),
                    }),
            });
        }

        var reservationId = request.ResolveId();
        if (reservationId is null)
        {
            return UnprocessableEntity(new
            {
                error = "WHITEBOARD_INVALID_REQUEST",
                details = new[]
                {
                    new
                    {
                        field = "reservationId",
                        messages = new[] { "Falta el identificador de la reserva o no es un GUID válido." },
                    },
                },
            });
        }

        var result = await service.EnsureRoomAsync(GetUserId(), reservationId.Value, ct);
        return result.ToActionResult();
    }

    /// <summary>
    /// Recupera la sala de una reserva (reingreso tras cerrar el panel). Es el mismo
    /// caso de uso que crear: reabrir es idempotente.
    /// </summary>
    [HttpGet("api/whiteboard/rooms/{reservationId:guid}")]
    public async Task<ActionResult<WhiteboardRoomDto>> Get(
        Guid reservationId, CancellationToken ct)
    {
        var result = await service.EnsureRoomAsync(GetUserId(), reservationId, ct);
        return result.ToActionResult();
    }

    /// <summary>
    /// Cierra la sesión y guarda el log de trazos. Idempotente: repetir el envío no
    /// duplica la fila ni recorta lo ya guardado.
    /// </summary>
    [HttpPost("api/whiteboard/rooms/{roomId}/finalize")]
    public async Task<ActionResult<WhiteboardSessionDto>> Finalize(
        string roomId, [FromBody] FinalizeWhiteboardRequest request, CancellationToken ct)
    {
        var result = await service.FinalizeAsync(GetUserId(), roomId, request, ct);

        if (result.IsNotFound)
            return NotFound(new { error = result.ErrorCode });

        if (!result.IsSuccess)
            return UnprocessableEntity(new { error = result.ErrorCode });

        return Ok(result.Value);
    }

    /// <summary>
    /// Devuelve la pizarra **guardada** de una reserva, con su log completo.
    ///
    /// Es el endpoint del historial (panel del estudiante y del tutor), no del
    /// add-on: **no reabre** la sala. Quien no es partícipe recibe 404, nunca 403
    /// (GOTCHA-034). Si la sesión nunca se guardó, 404 con
    /// `WHITEBOARD_SESSION_NOT_SAVED` para que la UI lo explique.
    /// </summary>
    [HttpGet("api/whiteboard/sessions/{reservationId:guid}")]
    public async Task<ActionResult<WhiteboardSessionDetailDto>> GetStored(
        Guid reservationId, CancellationToken ct)
    {
        var result = await service.GetStoredAsync(GetUserId(), reservationId, ct);

        // Los dos «no hay nada que ver» son 404: no ser partícipe (que no se debe
        // distinguir de «no existe») y no haber guardado nunca.
        if (!result.IsSuccess)
            return NotFound(new { error = result.ErrorCode });

        return Ok(result.Value);
    }

    /// <summary>
    /// Diagnóstico del transporte (solo Admin). Devuelve dónde falla la cadena
    /// service account → OAuth → escritura, en vez de un `STORE_UNAVAILABLE` mudo.
    /// No expone secretos: solo un código corto por paso.
    ///
    /// Comprueba **dos** cadenas independientes, porque un fallo en una no se ve
    /// desde la otra: el transporte realtime (RTDB) y la persistencia del cierre
    /// (tabla `whiteboard_sessions`). Sin la migración, dibujar funciona y
    /// «Guardar pizarra» devuelve 500.
    /// </summary>
    [HttpGet("api/whiteboard/diagnostics")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Diagnostics(CancellationToken ct)
    {
        var problem = await service.ProbeAsync(ct);
        var persistenceReady = await service.IsPersistenceReadyAsync(ct);

        return Ok(new
        {
            configured = service.IsConfigured,
            status = problem is null ? "OK" : problem,
            hint = problem switch
            {
                "NO_CONFIG" => "Falta Firebase__ServiceAccountJson en el proyecto api de Vercel.",
                "KEY_NOT_PEM" => "El JSON llego con los \\n doblemente escapados o sin private_key.",
                "OAUTH_REJECTED" => "Google rechazo el canje: revisa reloj del servidor y scopes.",
                "WRITE_REJECTED" => "La base rechazo la escritura: revisa la URL y los permisos IAM.",
                _ => "El transporte escribe correctamente.",
            },
            persistence = persistenceReady ? "OK" : "TABLE_MISSING",
            persistenceHint = persistenceReady
                ? "El cierre de sesión se puede guardar."
                : "Falta la tabla whiteboard_sessions: aplica el job `migrate` (dotnet ef database update).",
            databaseUrl = service.DatabaseUrl,
        });
    }

    /// <summary>
    /// Mantenimiento: borra del transporte las salas cuyo `expiresAt` ya pasó.
    ///
    /// Sin esto, cada sesión deja cientos de miles de puntos y el nodo crece para
    /// siempre. Se purga **solo por vencimiento**, nunca al cerrar: reabrir una sala
    /// guardada debe conservar el lienzo, y abrir una sala es idempotente.
    ///
    /// **Autenticación por secreto compartido, no por JWT.** Vercel Cron llama al
    /// endpoint sin usuario; manda `Authorization: Bearer $CRON_SECRET`. Se exige que
    /// el secreto esté configurado: si falta, el endpoint está apagado en lugar de
    /// abierto, de modo que un despliegue sin la variable no expone un borrado
    /// masivo.
    /// </summary>
    [HttpPost("api/whiteboard/maintenance/purge")]
    [AllowAnonymous]
    public async Task<ActionResult> Purge(
        [FromServices] IConfiguration configuration,
        [FromServices] ILogger<WhiteboardController> logger,
        CancellationToken ct)
    {
        // Nombre exacto del entorno: Vercel inyecta `CRON_SECRET` y envía él mismo
        // `Authorization: Bearer <valor>` en cada invocación del cron.
        var secret = configuration["CRON_SECRET"];
        if (string.IsNullOrWhiteSpace(secret))
            return NotFound();

        var provided = Request.Headers.Authorization.ToString();
        var expected = $"Bearer {secret}";

        // Comparación en tiempo constante: el secreto no debe filtrarse por el tiempo
        // de respuesta de una comparación corto-circuito.
        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(expected));

        if (!matches)
            return Unauthorized();

        var purged = await service.PurgeExpiredRoomsAsync(ct);
        logger.LogInformation("Purga de salas de pizarra: {Count} vencidas eliminadas", purged);

        return Ok(new { purged });
    }
}

/// <summary>Traduce los resultados del servicio al contrato `{ error }` del API.</summary>
internal static class WhiteboardResultExtensions
{
    public static ActionResult<WhiteboardRoomDto> ToActionResult(this WhiteboardRoomResult result)
    {
        if (result.IsNotFound)
            return new NotFoundObjectResult(new { error = result.ErrorCode });

        if (result.IsUnavailable)
            return new ObjectResult(new { error = result.ErrorCode })
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable,
            };

        if (!result.IsSuccess)
            return new UnprocessableEntityObjectResult(new { error = result.ErrorCode });

        return new OkObjectResult(result.Value);
    }
}
