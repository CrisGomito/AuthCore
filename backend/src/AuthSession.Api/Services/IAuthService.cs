using AuthSession.Api.DTOs;

namespace AuthSession.Api.Services;

public sealed record AuthServiceResult<T>(
    bool Succeeded,
    int StatusCode,
    string? ErrorCode,
    string? ErrorMessage,
    T? Data,
    string? RawSessionToken = null
);

public interface IAuthService
{
    Task<AuthServiceResult<AuthUserDto>> RegisterAsync(
        RegisterRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default);

    Task<AuthServiceResult<AuthUserDto>> LoginAsync(
        LoginRequestDto request,
        string? existingRawSessionToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default);

    Task<AuthServiceResult<AuthUserDto>> ValidateSessionAsync(
        string? rawSessionToken,
        CancellationToken ct = default);

    Task<bool> LogoutAsync(
        string? rawSessionToken,
        string? ipAddress,
        CancellationToken ct = default);

    Task<bool> ExpireSessionNowAsync(
        string? rawSessionToken,
        CancellationToken ct = default);

    Task<int> GetActiveSessionsCountAsync(int userId, CancellationToken ct = default);
}
