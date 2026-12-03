using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Contenido de la página de inicio: lectura pública (la portada lo consume sin
/// sesión) y edición exclusiva del Admin desde /admin/landing.
/// </summary>
[ApiController]
public class LandingController(LandingContentService service) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Contenido vigente de la landing (defaults si el Admin aún no guardó).</summary>
    [HttpGet("api/landing")]
    [AllowAnonymous] // sin PII: son textos públicos de marketing
    public async Task<ActionResult<LandingContentDto>> Get(CancellationToken ct)
        => Ok(await service.GetAsync(ct));

    /// <summary>Reemplaza el contenido completo (fila única; solo Admin).</summary>
    [HttpPut("api/admin/landing")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> Update(
        [FromBody] LandingContentDto request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(request, GetUserId(), ct);

        if (result.IsInvalid)
        {
            return UnprocessableEntity(new
            {
                error = result.ErrorCode ?? LandingContentErrors.Invalid,
                message = result.ErrorMessage,
            });
        }

        return Ok(result.Value!);
    }
}
