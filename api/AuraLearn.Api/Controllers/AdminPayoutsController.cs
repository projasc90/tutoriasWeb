using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Liquidaciones al tutor por SINPE (ADR-019). Solo Admin: registra el giro de
/// una o varias sesiones completadas, valida el comprobante y descuenta el total
/// del monedero del tutor.
/// </summary>
[ApiController]
[Route("api/admin/payouts")]
[Authorize(Roles = "Admin")]
public class AdminPayoutsController(TutorPayoutService service, IFileStorage storage) : ControllerBase
{
    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub")!);

    /// <summary>Sesiones completadas con crédito pendiente de girar (agrupables por tutor).</summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(IReadOnlyList<PendingTutorPayoutDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingTutorPayoutDto>>> GetPending(
        [FromQuery] Guid? tutorId, CancellationToken ct)
        => Ok(await service.GetPendingAsync(tutorId, ct));

    /// <summary>Historial de giros registrados (más recientes primero).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TutorPayoutBatchDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TutorPayoutBatchDto>>> GetHistory(
        [FromQuery] Guid? tutorId, CancellationToken ct)
        => Ok(await service.GetHistoryAsync(tutorId, ct));

    /// <summary>Detalle de un giro con las sesiones incluidas.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TutorPayoutBatchDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var detail = await service.GetDetailAsync(id, ct);
        return detail is null ? NotFound() : Ok(detail);
    }

    /// <summary>
    /// Adjunta el comprobante de un giro ya subido al storage y valida sus
    /// metadatos reales (mismo patrón que los documentos del tutor, ADR-009).
    /// Solo Admin: el archivo cuelga del id del propio Admin.
    /// </summary>
    [HttpPost("comprobante")]
    [RequestSizeLimit(ComprobanteLimits.MaxBytes + 1024)]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadComprobante(
        IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = TutorPayoutErrors.ProofInvalid });

        if (!CreateTutorPayoutValidator.AllowedContentTypes.Contains(file.ContentType)
            || file.Length > CreateTutorPayoutValidator.MaxProofBytes)
        {
            return BadRequest(new { error = TutorPayoutErrors.ProofInvalid });
        }

        await using var stream = file.OpenReadStream();
        var path = await storage.SaveComprobanteAsync(GetUserId(), file.FileName, stream, ct);

        return Created(string.Empty, new
        {
            storagePath = path,
            fileName = Path.GetFileName(file.FileName),
            contentType = file.ContentType,
            sizeBytes = file.Length,
        });
    }

    /// <summary>Descarga el comprobante de un giro (solo Admin).</summary>
    [HttpGet("{id:guid}/comprobante")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadComprobante(Guid id, CancellationToken ct)
    {
        var proof = await service.GetComprobanteAsync(id, ct);
        if (proof is null) return NotFound();

        var stream = await storage.OpenAsync(proof.StoragePath, ct);
        if (stream is null) return NotFound();

        return File(stream, proof.ContentType, proof.FileName);
    }

    /// <summary>
    /// Registra el giro: valida comprobante y monto, inserta lote + sesiones y
    /// debita el monedero del tutor en una transacción.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TutorPayoutBatchDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTutorPayoutRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, GetUserId(), ct);

        if (result.IsInvalid)
        {
            var problem = new ProblemDetails
            {
                Title = "No se pudo registrar el giro",
                Status = StatusCodes.Status422UnprocessableEntity,
            };
            problem.Extensions["error"] = result.ErrorCode;
            if (result.ExpectedAmountCrc is not null)
                problem.Extensions["expectedAmountCrc"] = result.ExpectedAmountCrc;
            return UnprocessableEntity(problem);
        }

        return Created($"/api/admin/payouts/{result.Value!.Id}", result.Value);
    }
}
