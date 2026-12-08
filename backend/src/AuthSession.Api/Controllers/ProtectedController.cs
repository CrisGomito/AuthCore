using System.Security.Claims;
using AuthSession.Api.DTOs;
using AuthSession.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AuthSession.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProtectedController(IAuthService authService) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ProtectedDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "UNAUTHORIZED",
                Detail = "Se requiere una sesión válida para acceder al panel protegido."
            });
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var fullName = User.FindFirstValue(ClaimTypes.Name) ?? "Usuario";
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "User";
        var expiresRaw = User.FindFirstValue("session_expires_utc");
        var expiresUtc = DateTime.TryParse(expiresRaw, out var parsed) ? parsed.ToUniversalTime() : DateTime.UtcNow;

        var activeCount = await authService.GetActiveSessionsCountAsync(userId, ct);

        return Ok(new ProtectedDashboardDto(
            Message: $"Acceso concedido al panel seguro para {fullName}.",
            AuthenticatedAs: fullName,
            Role: role,
            ServerTimeUtc: DateTime.UtcNow,
            SessionExpiresAtUtc: expiresUtc,
            ActiveSessionsCount: activeCount
        ));
    }

    [HttpGet("admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public IActionResult GetAdminResource()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "UNAUTHORIZED",
                Detail = "Debes iniciar sesión para acceder a este recurso."
            });
        }

        if (!User.IsInRole("Admin"))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "FORBIDDEN",
                Detail = "Tu rol actual no tiene permisos de administrador."
            });
        }

        return Ok(new
        {
            message = "Acceso concedido al módulo de administración.",
            verifiedRole = "Admin",
            timestampUtc = DateTime.UtcNow
        });
    }
}
