using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
    /// Diagnóstico del transporte (solo Admin). Devuelve dónde falla la cadena
    /// service account → OAuth → escritura, en vez de un `STORE_UNAVAILABLE` mudo.
    /// No expone secretos: solo un código corto por paso.
    /// </summary>
    [HttpGet("api/whiteboard/diagnostics")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Diagnostics(CancellationToken ct)
    {
        var problem = await service.ProbeAsync(ct);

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
            databaseUrl = service.DatabaseUrl,
        });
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
