using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Ingresos de la plataforma (solo Admin): cargos fijos de servicio cobrados al
/// estudiante y comisiones porcentuales retenidas al tutor al completar la
/// sesión. Es de solo lectura y existe para conciliar el control contable; el
/// detalle operativo del dinero sigue en <c>/api/admin/payments</c> y
/// <c>/api/admin/payouts</c>.
/// </summary>
[ApiController]
[Route("api/admin/revenue")]
[Authorize(Roles = "Admin")]
public class AdminRevenueController(PlatformRevenueService service) : ControllerBase
{
    /// <summary>
    /// Informe de ingresos del rango. Sin fechas devuelve los últimos 6 meses;
    /// el rango máximo es de 3 años (422 <c>REVENUE_INVALID_RANGE</c>).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PlatformRevenueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PlatformRevenueDto>> Get(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PlatformRevenueService.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await service.GetAsync(from, to, page, pageSize, ct);
        if (result.IsInvalid)
            return UnprocessableEntity(new { error = result.ErrorCode });

        return Ok(result.Value);
    }
}
