using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using AuraLearn.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Gestión de tutores desde el panel Admin: listado con estado de cuenta y
/// sesiones completadas, y edición del perfil profesional.
///
/// El catálogo público (<c>TutorsController</c>) sigue siendo anónimo y solo
/// expone tutores verificados; estas rutas viven bajo <c>api/admin</c>.
/// </summary>
[ApiController]
[Route("api/admin/tutors")]
[Authorize(Roles = "Admin")]
public class AdminTutorsController(AdminTutorService service) : ControllerBase
{
    /// <summary>
    /// Listado paginado de tutores (todos los estados de verificación).
    /// Filtros: texto (nombre/email/materias), estado de verificación y cuenta activa.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminTutorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery] string? query,
        [FromQuery] string? verificationStatus,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        VerificationStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(verificationStatus))
        {
            if (!Enum.TryParse<VerificationStatus>(verificationStatus, ignoreCase: true, out var parsed)
                || !Enum.IsDefined(parsed))
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Estado de verificación inválido. Valores: " +
                            "PendingReview, UnderReview, Verified, Rejected.",
                    Status = StatusCodes.Status400BadRequest,
                });
            }
            statusFilter = parsed;
        }

        var criteria = new AdminTutorSearchCriteria(query, statusFilter, isActive, page, pageSize);
        var result = await service.SearchAsync(criteria, ct);

        if (result.IsInvalid)
            return BadRequest(new ProblemDetails
            {
                Title = "Criterios de búsqueda inválidos",
                Status = StatusCodes.Status400BadRequest,
            });

        return Ok(result.Value);
    }

    /// <summary>
    /// Edita los datos del perfil del tutor (nombre, credenciales, institución,
    /// tarifa, bio, materias, destacado). No cambia el estado de la cuenta ni el
    /// de verificación: la cuenta se gestiona en <c>/api/admin/users</c>.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AdminTutorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] AdminUpdateTutorRequest request, CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, request, ct);

        if (result.IsNotFound)
            return NotFound(new ProblemDetails
            {
                Title = "Tutor no encontrado",
                Status = StatusCodes.Status404NotFound,
            });

        if (result.IsInvalid)
            return UnprocessableEntity(new { error = result.ErrorCode });

        return Ok(result.Value);
    }
}
