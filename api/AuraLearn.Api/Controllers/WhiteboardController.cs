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
        var result = await service.EnsureRoomAsync(GetUserId(), request.ReservationId, ct);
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
