using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Ganancias del tutor autenticado: pendiente de girar, total ya girado y sus
/// liquidaciones. Es de solo lectura y complementa el monedero (<c>GET /api/wallet</c>).
///
/// Acepta Tutor y Admin: un Admin con perfil de tutor puede revisar su panel sin
/// cambiar de cuenta (ADR-020).
/// </summary>
[ApiController]
[Route("api/tutors/me/payouts")]
[Authorize(Roles = "Tutor,Admin")]
public class TutorPayoutsController(TutorPayoutService service) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Resumen de ganancias del tutor actual.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TutorEarningsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TutorEarningsDto>> GetMine(CancellationToken ct)
    {
        var earnings = await service.GetForTutorUserAsync(GetUserId(), ct);
        return earnings is null ? Forbid() : Ok(earnings);
    }
}
