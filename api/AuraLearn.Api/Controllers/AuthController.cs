using AuraLearn.Application.Dto;
using AuraLearn.Application.Interfaces;
using AuraLearn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace AuraLearn.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AuthService authService, IUserRepository users) : ControllerBase
{
    /// <summary>Registra un usuario (rol Estudiante) y devuelve su JWT.</summary>
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request, ct);

        if (result.IsInvalid)
            return BadRequest(new ProblemDetails { Title = "Solicitud inválida", Status = StatusCodes.Status400BadRequest });

        if (result.IsConflict)
            return Conflict(new ProblemDetails { Title = "El email ya está registrado", Status = StatusCodes.Status409Conflict });

        return Created($"/api/auth/me", result.Value);
    }

    /// <summary>Autentica un usuario y devuelve su JWT.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(AuthErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);

        if (result.IsDisabled)
            return StatusCode(StatusCodes.Status403Forbidden, new AuthErrorResponse(AuthErrors.AccountDisabled));

        if (result.IsUnauthorized)
            return Unauthorized(new ProblemDetails { Title = "Credenciales inválidas", Status = StatusCodes.Status401Unauthorized });

        return Ok(result.Value);
    }

    /// <summary>
    /// Inicia sesión con Google: recibe el ID token de Firebase Auth y devuelve
    /// el JWT propio del API. El token se valida contra el emisor del proyecto;
    /// un token inválido, expirado o de otro proyecto responde 401.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(AuthErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LoginWithGoogle(GoogleLoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginWithGoogleAsync(request, ct);

        if (result.IsInvalid)
            return BadRequest(new ProblemDetails { Title = "Solicitud inválida", Status = StatusCodes.Status400BadRequest });

        if (result.IsDisabled)
            return StatusCode(StatusCodes.Status403Forbidden, new AuthErrorResponse(AuthErrors.AccountDisabled));

        if (result.IsUnauthorized)
            return Unauthorized(new ProblemDetails
            {
                Title = "No se pudo validar la sesión de Google",
                Status = StatusCodes.Status401Unauthorized,
            });

        return Ok(result.Value);
    }

    /// <summary>
    /// Datos del usuario autenticado (requiere Bearer token). Se leen de la base
    /// y no de los claims: el JWT no transporta la foto ni todos los datos, y
    /// así el perfil refleja cambios posteriores al login sin exigir re-login.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(rawId, out var userId))
            return Unauthorized();

        var user = await users.GetByIdAsync(userId, ct);
        if (user is null)
            return Unauthorized();

        return Ok(new
        {
            Id = user.Id,
            Email = user.Email,
            Role = user.Role.ToString(),
            FullName = user.FullName,
            PhotoUrl = user.PhotoUrl,
        });
    }
}
