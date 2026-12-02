using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Endpoints de reseñas: calificar una sesión finalizada, editar dentro de 24 h
/// y consultar reseñas propias o públicas de un tutor.
/// </summary>
[ApiController]
[Route("api/reviews")]
public class ReviewsController(ReviewService service) : ControllerBase
{
    private Guid GetUserId()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)
              ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    /// <summary>Crea la reseña de una reserva finalizada. Solo el estudiante dueño.</summary>
    [HttpPost]
    [Authorize(Roles = "Estudiante")]
    [ProducesResponseType(typeof(MyReviewDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(GetUserId(), request, ct);

        if (result.IsNotFound) return NotFound(new { error = ReviewErrors.NotFound });
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict) return Conflict(new { error = result.ErrorMessage });

        if (result.IsInvalid)
        {
            var status = result.ErrorMessage == ReviewErrors.NotEligible
                ? StatusCodes.Status422UnprocessableEntity
                : StatusCodes.Status400BadRequest;
            return StatusCode(status, new { error = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetMine), null, result.Value);
    }

    /// <summary>Edita una reseña propia dentro de las primeras 24 h.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Estudiante")]
    [ProducesResponseType(typeof(MyReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(object), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdateReviewRequest request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, GetUserId(), request, ct);

        if (result.IsNotFound) return NotFound(new { error = ReviewErrors.NotFound });
        if (result.IsForbidden) return Forbid();
        if (result.IsConflict) return Conflict(new { error = result.ErrorMessage });
        if (result.IsInvalid) return BadRequest(new { error = result.ErrorMessage });

        return Ok(result.Value);
    }

    /// <summary>Reseñas escritas por el estudiante autenticado.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Estudiante")]
    [ProducesResponseType(typeof(IReadOnlyList<MyReviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var items = await service.GetMineAsync(GetUserId(), ct);
        return Ok(items);
    }

    /// <summary>Reseñas públicas de un tutor (perfil /tutores/[id]).</summary>
    [HttpGet("tutor/{tutorId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ReviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByTutor(
        Guid tutorId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var result = await service.GetByTutorAsync(tutorId, page, pageSize, ct);
        return Ok(result);
    }
}
