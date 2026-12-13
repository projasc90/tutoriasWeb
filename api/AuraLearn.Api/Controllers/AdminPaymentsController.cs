using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Cola de comprobantes pendientes de revisión (confirmación manual SINPE).
/// </summary>
[ApiController]
[Route("api/admin/payments")]
[Authorize(Roles = "Admin")]
public class AdminPaymentsController(
    ReservationService service,
    IReservationRepository reservations,
    IFileStorage storage) : ControllerBase
{
    /// <summary>Lista todos los comprobantes pendientes de revisión.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminPaymentDto>>> GetPending(CancellationToken ct)
    {
        var pending = await reservations.GetPendingComprobantesAsync(ct);
        var dtos = pending.Select(r => new AdminPaymentDto(
            r.Id,
            r.StudentId,
            r.Student.FullName,
            r.Slot.TutorId,
            r.Slot.Tutor.Name,
            r.Slot.StartAt,
            r.PriceCrc,
            r.ConfirmationNumber!,
            r.ComprobanteAmountCrc,
            r.ComprobantePhone,
            r.ComprobanteSubmittedAt!.Value)
        {
            PlatformFeeCrc = r.PlatformFeeCrc,
        }).ToList();

        return Ok(dtos);
    }

    /// <summary>El Admin aprueba o rechaza un comprobante.</summary>
    [HttpPatch("{reservationId:guid}")]
    public async Task<ActionResult> Decide(
        Guid reservationId,
        [FromBody] DecidePaymentRequest request,
        CancellationToken ct)
    {
        if (request.Decision is not ("approve" or "reject"))
            return BadRequest();

        if (request.Decision == "reject" && string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { error = "REJECTION_REQUIRES_REASON" });

        var result = await service.DecideAsync(reservationId, request.Decision, request.Reason, ct);

        if (result.IsNotFound) return NotFound();
        if (result.IsConflict)
            return Conflict(new { error = "RESERVATION_NOT_PENDING" });
        if (result.IsInvalid)
            return UnprocessableEntity(new { error = "INVALID_REQUEST" });

        return NoContent();
    }

    /// <summary>
    /// Descarga el comprobante que subió el estudiante (imagen o PDF). Solo Admin:
    /// el archivo es la evidencia del pago y se revisa en la cola.
    /// </summary>
    [HttpGet("{reservationId:guid}/comprobante")]
    public async Task<IActionResult> DownloadComprobante(Guid reservationId, CancellationToken ct)
    {
        var reservation = await reservations.GetByIdAsync(reservationId, ct);
        if (reservation is null || reservation.ComprobanteStoragePath is null)
            return NotFound();

        var stream = await storage.OpenAsync(reservation.ComprobanteStoragePath, ct);
        if (stream is null) return NotFound();

        return File(
            stream,
            reservation.ComprobanteContentType ?? "application/octet-stream",
            reservation.ComprobanteFileName ?? "comprobante");
    }
}
