using System.Security.Cryptography;
using System.Text;
using AuthSession.Api.Options;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AuthSession.Api.Middleware;

public sealed class CsrfValidationMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Get,
        HttpMethods.Head,
        HttpMethods.Options,
        HttpMethods.Trace
    };

    public async Task InvokeAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        IOptions<AuthCookieOptions> options)
    {
        if (SafeMethods.Contains(context.Request.Method))
        {
            await next(context);
            return;
        }

        var settings = options.Value;
        var xsrfCookie = context.Request.Cookies[settings.XsrfCookieName];
        var xsrfHeader = context.Request.Headers[settings.XsrfHeaderName].ToString();

        var cookieMatchesHeader =
            !string.IsNullOrWhiteSpace(xsrfCookie) &&
            !string.IsNullOrWhiteSpace(xsrfHeader) &&
            FixedTimeEquals(xsrfCookie, xsrfHeader);

        if (!cookieMatchesHeader)
        {
            await WriteForbiddenAsync(context, "Token CSRF/XSRF faltante o inválido.");
            return;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            await WriteForbiddenAsync(context, "Validación Antiforgery rechazada.");
            return;
        }

        await next(context);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }

    private static async Task WriteForbiddenAsync(HttpContext context, string detail)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "CSRF Validation Failed",
            Detail = detail
        });
    }
}
