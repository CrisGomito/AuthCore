using System.Security.Claims;
using AuthSession.Api.Options;
using AuthSession.Api.Services;
using Microsoft.Extensions.Options;

namespace AuthSession.Api.Middleware;

public sealed class SessionAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        IAuthService authService,
        IOptions<AuthCookieOptions> options)
    {
        var cookieName = options.Value.SessionCookieName;
        if (context.Request.Cookies.TryGetValue(cookieName, out var rawToken) &&
            !string.IsNullOrWhiteSpace(rawToken))
        {
            var validation = await authService.ValidateSessionAsync(rawToken, context.RequestAborted);
            if (validation.Succeeded && validation.Data is not null)
            {
                var user = validation.Data;
                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new(ClaimTypes.Name, user.FullName),
                    new(ClaimTypes.Email, user.Email),
                    new(ClaimTypes.Role, user.Role),
                    new("session_expires_utc", user.SessionExpiresAtUtc.ToString("O")),
                    new("session_fingerprint", user.SessionFingerprint)
                };

                var identity = new ClaimsIdentity(claims, "HttpOnlySessionCookie");
                context.User = new ClaimsPrincipal(identity);
            }
        }

        await next(context);
    }
}
