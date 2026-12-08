using AuthSession.Api.DTOs;
using AuthSession.Api.Options;
using AuthSession.Api.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AuthSession.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    IAuthService authService,
    IAntiforgery antiforgery,
    IOptions<AuthCookieOptions> cookieOptions) : ControllerBase
{
    private readonly AuthCookieOptions _options = cookieOptions.Value;

    [HttpGet("csrf-token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        if (!string.IsNullOrEmpty(tokens.RequestToken))
        {
            Response.Cookies.Append(_options.XsrfCookieName, tokens.RequestToken, new CookieOptions
            {
                HttpOnly = false, // Legible por Angular HttpClientXsrfModule / Interceptor
                Secure = _options.RequireHttpsMetadata,
                SameSite = _options.ResolveSameSiteMode(),
                IsEssential = true,
                Path = "/"
            });
        }

        return Ok(new { csrfToken = tokens.RequestToken });
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            ct);

        if (!result.Succeeded || result.Data is null || string.IsNullOrEmpty(result.RawSessionToken))
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode,
                Detail = result.ErrorMessage
            });
        }

        AppendSessionCookie(result.RawSessionToken, result.Data.SessionExpiresAtUtc);
        return StatusCode(StatusCodes.Status201Created, result.Data);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        var existingToken = Request.Cookies[_options.SessionCookieName];

        var result = await authService.LoginAsync(
            request,
            existingToken,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            ct);

        if (!result.Succeeded || result.Data is null || string.IsNullOrEmpty(result.RawSessionToken))
        {
            return StatusCode(result.StatusCode, new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.ErrorCode,
                Detail = result.ErrorMessage
            });
        }

        AppendSessionCookie(result.RawSessionToken, result.Data.SessionExpiresAtUtc);
        return Ok(result.Data);
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var rawToken = Request.Cookies[_options.SessionCookieName];
        var result = await authService.ValidateSessionAsync(rawToken, ct);

        if (!result.Succeeded || result.Data is null)
        {
            DeleteSessionCookie();
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = result.ErrorCode,
                Detail = result.ErrorMessage
            });
        }

        return Ok(result.Data);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var rawToken = Request.Cookies[_options.SessionCookieName];
        await authService.LogoutAsync(rawToken, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        DeleteSessionCookie();

        return Ok(new { message = "Sesión cerrada y cookie eliminada correctamente." });
    }

    [HttpPost("simulate-expiry")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SimulateExpiry(CancellationToken ct)
    {
        var rawToken = Request.Cookies[_options.SessionCookieName];
        var expired = await authService.ExpireSessionNowAsync(rawToken, ct);
        if (!expired)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "NO_SESSION",
                Detail = "No hay una sesión activa para expirar."
            });
        }

        return Ok(new { message = "Sesión marcada como expirada en base de datos." });
    }

    private void AppendSessionCookie(string rawSessionToken, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(_options.SessionCookieName, rawSessionToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = _options.RequireHttpsMetadata,
            SameSite = _options.ResolveSameSiteMode(),
            Expires = new DateTimeOffset(expiresAtUtc),
            IsEssential = true,
            Path = "/"
        });
    }

    private void DeleteSessionCookie()
    {
        Response.Cookies.Delete(_options.SessionCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = _options.RequireHttpsMetadata,
            SameSite = _options.ResolveSameSiteMode(),
            Path = "/"
        });
    }
}
