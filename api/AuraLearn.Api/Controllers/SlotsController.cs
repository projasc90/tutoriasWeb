using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Endpoints de consulta de slots disponibles de un tutor.
/// </summary>
[ApiController]
[Route("api/tutors/{tutorId:guid}/slots")]
public class SlotsController(
    SlotAvailabilityService availability,
    IBookingRulesRepository bookingRules) : ControllerBase
{
    /// <summary>
    /// Slots <b>reservables</b> de un tutor en un rango [from, to) UTC.
    /// Ensure-ahead (ADR-005): antes de responder, genera y persiste
    /// idempotentemente los slots faltantes del tutor en el rango.
    /// Sin rango explícito, el horizonte usa la ventana máxima definida por el
    /// Admin (default 14 días).
    ///
    /// Las horas con reserva que bloquea el slot (PendingPayment / Confirmed) se
    /// excluyen aquí: el selector no debe ofrecer un horario que el POST
    /// rechazaría con 409.
    /// </summary>
    [HttpGet]
    [AllowAnonymous] // el catálogo es público; la reserva requiere auth
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> GetSlots(
        Guid tutorId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var fromUtc = from ?? now;
        var horizonDays = (await bookingRules.GetAsync(ct))?.BookingHorizonDays
            ?? BookingRulesDefaults.BookingHorizonDays;
        var toUtc = to ?? now.AddDays(horizonDays);

        var slots = await availability.GetBookableAsync([tutorId], fromUtc, toUtc, ct);
        return Ok(SlotQueryService.ToDtos(slots));
    }
}
