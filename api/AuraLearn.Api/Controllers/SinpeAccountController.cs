using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Cuenta SINPE Móvil de la plataforma: lectura pública (el estudiante debe ver
/// número, titular y motivo en el checkout) y edición exclusiva del Admin.
/// </summary>
[ApiController]
public class SinpeAccountController(SinpeAccountService service) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Cuenta SINPE vigente (sin PII: son los datos que paga el estudiante).</summary>
    [HttpGet("api/sinpe-account")]
    [AllowAnonymous]
    public async Task<ActionResult<SinpeAccountDto>> Get(CancellationToken ct)
        => Ok(await service.GetAsync(ct));

    /// <summary>Configura la cuenta SINPE (fila única, auditoría del Admin).</summary>
    [HttpPut("api/admin/sinpe-account")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Update(
        [FromBody] UpdateSinpeAccountRequest request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(request, GetUserId(), ct);

        if (result.IsInvalid)
            return UnprocessableEntity(new { error = result.ErrorCode ?? SinpeAccountErrors.Invalid });

        return Ok(result.Value!);
    }
}
