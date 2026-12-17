using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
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
public class LandingController(
    LandingContentService service,
    LandingImageService images,
    IReviewRepository reviews) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Contenido vigente de la landing (defaults si el Admin aún no guardó).</summary>
    [HttpGet("api/landing")]
    [AllowAnonymous] // sin PII: son textos públicos de marketing
    public async Task<ActionResult<LandingContentDto>> Get(CancellationToken ct)
        => Ok(await service.GetAsync(ct));

    /// <summary>
    /// Calificación real de la plataforma para el badge del hero. Es un dato
    /// derivado de las reseñas (no editable): el Admin solo decide si se muestra
    /// (<c>hero.showcase.showRating</c>). Público y cacheado 60 s.
    /// </summary>
    [HttpGet("api/landing/rating")]
    [AllowAnonymous]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType(typeof(PlatformRatingDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlatformRatingDto>> GetRating(CancellationToken ct)
    {
        var (average, count) = await reviews.GetPlatformStatsAsync(ct);
        return Ok(new PlatformRatingDto(average, count));
    }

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
                // Lista completa: la UI marca los campos y dice cuál falla, en
                // vez de un mensaje genérico que apunta al bloque equivocado.
                errors = result.Errors ?? [],
            });
        }

        return Ok(result.Value!);
    }

    /// <summary>
    /// Imagen vigente del recuadro del hero (pública: es la portada).
    ///
    /// Devuelve 404 cuando el documento no define imagen o cuando el valor es
    /// una URL externa: en ese segundo caso el propio hero carga el origen
    /// remoto y este endpoint no debe intervenir.
    /// </summary>
    [HttpGet("api/landing/hero-image")]
    [AllowAnonymous]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHeroImage(CancellationToken ct)
    {
        var image = await images.GetHeroImageAsync(ct);
        if (image is null) return NotFound();

        return File(image.Content, image.ContentType);
    }

    /// <summary>
    /// Sube la imagen del recuadro (multipart, solo Admin). Es el camino de
    /// respaldo cuando la subida directa al Blob no está disponible (dev local).
    /// El Admin sigue siendo responsable de guardar el documento con la ruta.
    /// </summary>
    [HttpPost("api/admin/landing/hero-image")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(LandingImageService.MaxSizeBytes + 1024)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> UploadHeroImage(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails
            {
                Title = "Archivo requerido (multipart: file)",
                Status = StatusCodes.Status400BadRequest,
            });

        await using var stream = file.OpenReadStream();
        var result = await images.UploadAsync(
            GetUserId(), file.FileName, file.ContentType, file.Length, stream, ct);

        if (result.IsInvalid)
            return BadRequest(new ProblemDetails
            {
                Title = "Imagen inválida: JPEG/PNG/WebP, ≤ 5 MB",
                Status = StatusCodes.Status400BadRequest,
            });

        return Ok(new { storagePath = result.StoragePath });
    }

    /// <summary>
    /// Confirma una subida directa al store (ADR-009): el navegador sube el
    /// archivo y aquí solo se envían las referencias. Se valida con los
    /// metadatos reales del blob antes de aceptar la ruta.
    /// </summary>
    [HttpPost("api/admin/landing/hero-image/attach")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> ConfirmHeroImage(
        [FromBody] ConfirmLandingImageRequest request, CancellationToken ct)
    {
        var result = await images.ConfirmAsync(
            GetUserId(), request.StoragePath, request.SizeBytes, request.ContentType, ct);

        if (result.IsInvalid)
            return BadRequest(new ProblemDetails
            {
                Title = "La imagen no está disponible en el almacenamiento (JPEG/PNG/WebP, ≤ 5 MB).",
                Status = StatusCodes.Status400BadRequest,
            });

        return Ok(new { storagePath = result.StoragePath });
    }
}
