using AuraLearn.Application.Dto;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraLearn.Api.Controllers;

/// <summary>
/// Catálogos de plataforma: listas de apoyo para filtros y formularios
/// (instituciones, niveles, disponibilidades, zonas horarias, materias
/// sugeridas y límites de negocio). Sin PII → lectura anónima.
/// </summary>
[ApiController]
public class CatalogsController(CatalogsService service) : ControllerBase
{
    /// <summary>Catálogos vigentes; nunca vacío (cae a los defaults del código).</summary>
    [HttpGet("api/catalogs")]
    [AllowAnonymous]
    public async Task<ActionResult<CatalogsDto>> Get(CancellationToken ct)
        => Ok(await service.GetAsync(ct));
}
