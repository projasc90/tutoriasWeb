using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Endpoints de reservas: crear, comprobante, cancelar, consultar.
/// </summary>
[ApiController]
[Route("api/reservations")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly ReservationService _service;
    private readonly IFileStorage _storage;

    public ReservationsController(ReservationService service, IFileStorage storage)
    {
        _service = service;
        _storage = storage;
    }

    private Guid GetUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
              ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    /// <summary>Reservas del estudiante autenticado (panel /mis-tutorias).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReservationDto>>> GetMine(CancellationToken ct)
    {
        var id = GetUserId();
        var reservations = await _service.GetByStudentAsync(id, ct);
        return Ok(reservations);
    }

    /// <summary>Sesiones que imparte el tutor autenticado (panel /tutor/sesiones).</summary>
    [HttpGet("tutor-sessions")]
    public async Task<ActionResult<IReadOnlyList<ReservationDto>>> GetTutorSessions(CancellationToken ct)
    {
        // Admin incluido: si además tiene perfil de tutor, ve su propio panel (ADR-020).
        if (!User.IsInRole("Tutor") && !User.IsInRole("Admin"))
            return Forbid();

        var sessions = await _service.GetByTutorUserAsync(GetUserId(), ct);
        return Ok(sessions);
    }

    /// <summary>Detalle de una reserva (polling del checkout).</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReservationDto>> GetById(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var isAdmin = User.IsInRole("Admin");
        var result = await _service.GetByIdAsync(id, userId, isAdmin, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();

        return Ok(result.Value);
    }

    /// <summary>Crea una reserva idempotente (idempotencyKey en el body). Solo Estudiante.</summary>
    [HttpPost]
    [Authorize(Roles = "Estudiante")]
    public async Task<ActionResult<ReservationDto>> Create(
        [FromBody] CreateReservationRequest request,
        CancellationToken ct)
    {
        var studentId = GetUserId();
        var result = await _service.CreateAsync(studentId, request, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsConflict) return Conflict(new { error = "SLOT_ALREADY_RESERVED" });
        if (result.IsInvalid) return UnprocessableEntity(new { error = "SLOT_IN_PAST_OR_SELF_BOOKING" });

        if (result.IsFound)
            return Ok(result.Value); // replay idempotente → 200

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Crea un bloque de 1..4 sesiones <b>continuas</b> del mismo tutor pagadas con
    /// un solo comprobante SINPE (ADR-021). Solo Estudiante.
    ///
    /// Todo o nada: si una de las horas ya está tomada, no se crea ninguna.
    /// </summary>
    [HttpPost("block")]
    [Authorize(Roles = "Estudiante")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReservationDto>> CreateBlock(
        [FromBody] CreateBookingBlockRequest request,
        CancellationToken ct)
    {
        var result = await _service.CreateBlockAsync(GetUserId(), request, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsConflict)
            return Conflict(new { error = BookingBlockErrors.SlotAlreadyReserved });
        if (result.IsInvalid)
        {
            var ids = request.SlotIds?.Distinct().ToList() ?? [];
            var code = ids.Count is < 1 or > BookingBlockLimits.MaxSessions
                ? BookingBlockErrors.InvalidCount
                : BookingBlockErrors.NotContiguous;
            return UnprocessableEntity(new { error = code });
        }

        if (result.IsFound)
            return Ok(result.Value); // replay idempotente → 200

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>
    /// Guarda los temas de la sesión que el estudiante escribe en el checkout
    /// (opcional). El tutor los ve junto al nombre del alumno en su panel.
    /// Se puede llamar antes o después de subir el comprobante: no bloquea el pago.
    /// </summary>
    [HttpPut("{id:guid}/topics")]
    [Authorize(Roles = "Estudiante")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReservationDto>> UpdateTopics(
        Guid id,
        [FromBody] UpdateReservationTopicsRequest request,
        CancellationToken ct)
    {
        var result = await _service.UpdateTopicsAsync(id, GetUserId(), request, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict) return Conflict(new { error = "RESERVATION_NOT_EDITABLE" });
        if (result.IsInvalid) return UnprocessableEntity(new { error = "TOPICS_TOO_LONG" });

        return Ok(result.Value);
    }

    /// <summary>Estudiante sube el comprobante SINPE (queda en cola del Admin). Solo Estudiante.</summary>
    [HttpPost("{id:guid}/comprobante")]
    [Authorize(Roles = "Estudiante")]
    public async Task<ActionResult<ReservationDto>> SubmitComprobante(
        Guid id,
        [FromBody] SubmitComprobanteRequest request,
        CancellationToken ct)
    {
        var studentId = GetUserId();
        var reservation = await _service.GetByIdAsync(id, studentId, false, ct);
        if (reservation.IsNotFound) return NotFound();
        if (reservation.IsForbidden) return Forbid();

        var result = await _service.SubmitComprobanteAsync(id, request, ct);

        if (result.IsConflict)
            return Conflict(new { error = "COMPROBANTE_REUTILIZADO_O_RESERVA_NO_PENDIENTE" });
        if (result.IsInvalid)
            return UnprocessableEntity(new { error = "VALIDATION_FAILED" });

        return Accepted(result.Value);
    }

    /// <summary>
    /// Sube el archivo del comprobante (imagen o PDF) y devuelve la referencia para
    /// enviarla en <c>POST .../comprobante</c>.
    ///
    /// Es el camino **multipart**, usado cuando el store de Vercel Blob no está
    /// conectado (dev local). En producción el navegador sube directo al blob
    /// (categoría <c>comprobante</c>) y esta ruta no se usa.
    ///
    /// El archivo queda bajo el id del estudiante: nadie puede subir por otro.
    /// </summary>
    [HttpPost("{id:guid}/comprobante/file")]
    [Authorize(Roles = "Estudiante")]
    [RequestSizeLimit(ComprobanteLimits.MaxBytes + 1024)]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadComprobanteFile(
        Guid id, IFormFile? file, CancellationToken ct)
    {
        var studentId = GetUserId();

        // La reserva debe ser del estudiante (no se sube a la de otro).
        var reservation = await _service.GetByIdAsync(id, studentId, false, ct);
        if (reservation.IsNotFound) return NotFound();
        if (reservation.IsForbidden) return Forbid();

        // Sin [ApiController] inferiría un 400 genérico de binding cuando falta
        // el archivo; el cliente espera el contrato { error } del resto del API.
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "COMPROBANTE_INVALIDO" });

        if (!ComprobanteLimits.AllowedContentTypes.Contains(file.ContentType)
            || file.Length > ComprobanteLimits.MaxBytes)
        {
            return BadRequest(new { error = "COMPROBANTE_INVALIDO" });
        }

        await using var stream = file.OpenReadStream();
        var path = await _storage.SaveComprobanteAsync(studentId, file.FileName, stream, ct);

        return Created(string.Empty, new
        {
            storagePath = path,
            fileName = Path.GetFileName(file.FileName),
            contentType = file.ContentType,
            sizeBytes = file.Length,
        });
    }

    /// <summary>Estudiante cancela su reserva. Solo Estudiante.</summary>
    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Roles = "Estudiante")]
    public async Task<ActionResult<ReservationDto>> Cancel(Guid id, CancellationToken ct)
    {
        var studentId = GetUserId();
        var result = await _service.CancelAsync(id, studentId, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict)
            return Conflict(new { error = "CANNOT_CANCEL_IN_TERMINAL_STATE" });

        return Ok(result.Value);
    }

    /// <summary>
    /// El tutor dueño cancela una sesión que todavía no ha ocurrido, con una
    /// justificación obligatoria. Si el estudiante ya había pagado, recupera el
    /// monto <b>íntegro</b> en su monedero (la causa es del tutor, no suya).
    ///
    /// Una sesión <c>Confirmed</c> ya vencida no se cancela: se completa.
    /// </summary>
    [HttpPatch("{id:guid}/tutor-cancel")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ReservationDto>> CancelByTutor(
        Guid id,
        [FromBody] CancelReservationByTutorRequest request,
        CancellationToken ct)
    {
        // Admin incluido: la propiedad se valida contra Slot.Tutor.UserId en el
        // servicio, igual que /complete y /meet (ADR-020). Un Admin sin perfil de
        // tutor recibe 403 desde ahí.
        if (!User.IsInRole("Tutor") && !User.IsInRole("Admin"))
            return Forbid();

        var result = await _service.CancelByTutorAsync(id, GetUserId(), request, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict)
            return Conflict(new { error = "CANNOT_CANCEL_IN_TERMINAL_STATE" });

        if (result.IsInvalid)
        {
            // Dos causas distintas de 422 en el mismo flag: se distinguen aquí
            // derivando del request, igual que CreateBlock con los códigos del bloque.
            var reasonLength = request.Reason?.Trim().Length ?? 0;
            var reasonInvalid =
                reasonLength < CancelReservationByTutorRequest.MinReasonLength
                || reasonLength > CancelReservationByTutorRequest.MaxReasonLength;

            return UnprocessableEntity(new
            {
                error = reasonInvalid ? "CANCEL_REASON_INVALID" : "SESSION_ALREADY_ENDED",
            });
        }

        return Ok(result.Value);
    }

    /// <summary>El tutor dueño marca la sesión como concluida (con liquidación).</summary>
    [HttpPatch("{id:guid}/complete")]    public async Task<ActionResult> Complete(Guid id, CancellationToken ct)
    {
        // El servicio valida la propiedad con Slot.Tutor.UserId, así que un Admin
        // sin perfil de tutor recibe 403 igual: aquí solo se admite el rol.
        if (!User.IsInRole("Tutor") && !User.IsInRole("Admin"))
            return Forbid();

        var result = await _service.CompleteAsync(id, GetUserId(), ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict)
            return Conflict(new { error = "RESERVATION_NOT_CONFIRMED" });
        if (result.IsInvalid)
            return UnprocessableEntity(new { error = "SESSION_NOT_ENDED" });

        return NoContent();
    }

    /// <summary>
    /// Reintenta crear el enlace de la videollamada de una reserva confirmada
    /// (ADR-017). Lo usa el panel cuando la creación automática al confirmar el
    /// pago falló. Admin o el tutor dueño. Idempotente.
    /// </summary>
    [HttpPost("{id:guid}/meet")]
    public async Task<ActionResult<ReservationDto>> EnsureMeetLink(Guid id, CancellationToken ct)
    {
        var result = await _service.EnsureMeetLinkAsync(
            id, GetUserId(), User.IsInRole("Admin"), ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict) return Conflict(new { error = "RESERVATION_NOT_CONFIRMED" });
        if (result.IsGone) return NotFound();
        if (result.IsUnavailable)
            return StatusCode(503, new { error = "MEET_NOT_CONFIGURED" });

        // 200 también cuando Google falló: el diagnóstico viaja en meetSyncError y
        // la UI decide si vuelve a ofrecer el reintento.
        return Ok(result.Value);
    }
}
