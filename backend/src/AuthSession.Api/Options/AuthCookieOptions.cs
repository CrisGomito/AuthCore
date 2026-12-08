namespace AuthSession.Api.Options;

public sealed class AuthCookieOptions
{
    public const string SectionName = "AuthCookie";

    public string SessionCookieName { get; set; } = "AuthSession.Sid";
    public string XsrfCookieName { get; set; } = "XSRF-TOKEN";
    public string XsrfHeaderName { get; set; } = "X-XSRF-TOKEN";
    public int SessionLifetimeMinutes { get; set; } = 30;
    public bool SlidingExpiration { get; set; } = true;
    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 5;
    public bool RequireHttpsMetadata { get; set; } = true;
    public string SameSite { get; set; } = "None";

    public SameSiteMode ResolveSameSiteMode() => SameSite.ToLowerInvariant() switch
    {
        "strict" => SameSiteMode.Strict,
        "lax" => SameSiteMode.Lax,
        _ => SameSiteMode.None
    };
}
