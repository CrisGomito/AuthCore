using AuthSession.Api.DTOs;
using AuthSession.Api.Models;
using AuthSession.Api.Options;
using AuthSession.Api.Repositories;
using Microsoft.Extensions.Options;

namespace AuthSession.Api.Services;

public sealed class AuthService(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordHashService crypto,
    IOptions<AuthCookieOptions> cookieOptions) : IAuthService
{
    private readonly AuthCookieOptions _options = cookieOptions.Value;

    public async Task<AuthServiceResult<AuthUserDto>> RegisterAsync(
        RegisterRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await users.ExistsByEmailAsync(normalizedEmail, ct))
        {
            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status400BadRequest, "EMAIL_EXISTS",
                "Ya existe una cuenta registrada con ese correo electrónico.", null);
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.PasswordHash = crypto.HashPassword(user, request.Password);

        await users.AddAsync(user, ct);
        await users.SaveChangesAsync(ct);

        var (rawToken, session) = await IssueNewSessionAsync(user, ipAddress, userAgent, ct);

        await users.AddAuditLogAsync(new AuthAuditLog
        {
            UserId = user.Id,
            EventType = "REGISTER_SUCCESS",
            Detail = "Cuenta creada y sesión inicial emitida.",
            IpAddress = ipAddress
        }, ct);
        await users.SaveChangesAsync(ct);

        return new AuthServiceResult<AuthUserDto>(
            true,
            StatusCodes.Status201Created,
            null,
            null,
            MapUserDto(user, session, regenerated: false),
            rawToken);
    }

    public async Task<AuthServiceResult<AuthUserDto>> LoginAsync(
        LoginRequestDto request,
        string? existingRawSessionToken,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || !user.IsActive)
        {
            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status401Unauthorized, "INVALID_CREDENTIALS",
                "Correo o contraseña incorrectos.", null);
        }

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            var secondsLeft = (int)Math.Ceiling((user.LockoutEndUtc.Value - now).TotalSeconds);
            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status429TooManyRequests, "ACCOUNT_LOCKED",
                $"Cuenta bloqueada temporalmente por demasiados intentos. Reintenta en {secondsLeft} segundos.", null);
        }

        if (!crypto.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            user.FailedLoginAttempts++;
            user.UpdatedAtUtc = now;

            if (user.FailedLoginAttempts >= _options.MaxFailedAttempts)
            {
                user.LockoutEndUtc = now.AddMinutes(_options.LockoutMinutes);
                user.FailedLoginAttempts = 0;
            }

            await users.AddAuditLogAsync(new AuthAuditLog
            {
                UserId = user.Id,
                EventType = "LOGIN_FAILED",
                Detail = "Intento con contraseña inválida.",
                IpAddress = ipAddress
            }, ct);
            await users.SaveChangesAsync(ct);

            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status401Unauthorized, "INVALID_CREDENTIALS",
                "Correo o contraseña incorrectos.", null);
        }

        // Restablecer intentos fallidos
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.UpdatedAtUtc = now;

        // Regeneración de sesión: revocar cualquier sesión previa para mitigar Session Fixation
        var regenerated = false;
        if (!string.IsNullOrWhiteSpace(existingRawSessionToken))
        {
            var previousHash = crypto.ComputeTokenHash(existingRawSessionToken);
            var previousSession = await sessions.GetByTokenHashAsync(previousHash, ct);
            if (previousSession is not null && !previousSession.IsRevoked)
            {
                previousSession.IsRevoked = true;
                previousSession.RevokedAtUtc = now;
                previousSession.RevocationReason = "RegeneratedOnLogin";
                regenerated = true;
            }
        }

        var (newRawToken, newSession) = await IssueNewSessionAsync(user, ipAddress, userAgent, ct);

        await users.AddAuditLogAsync(new AuthAuditLog
        {
            UserId = user.Id,
            EventType = regenerated ? "LOGIN_SESSION_REGENERATED" : "LOGIN_SUCCESS",
            Detail = regenerated
                ? "Sesión previa revocada y nuevo identificador emitido."
                : "Inicio de sesión exitoso.",
            IpAddress = ipAddress
        }, ct);
        await users.SaveChangesAsync(ct);

        return new AuthServiceResult<AuthUserDto>(
            true,
            StatusCodes.Status200OK,
            null,
            null,
            MapUserDto(user, newSession, regenerated),
            newRawToken);
    }

    public async Task<AuthServiceResult<AuthUserDto>> ValidateSessionAsync(
        string? rawSessionToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawSessionToken))
        {
            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status401Unauthorized, "NO_SESSION",
                "No existe una sesión activa.", null);
        }

        var now = DateTime.UtcNow;
        var tokenHash = crypto.ComputeTokenHash(rawSessionToken);
        var session = await sessions.GetByTokenHashAsync(tokenHash, ct);

        if (session is null || session.IsRevoked || !session.User.IsActive)
        {
            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status401Unauthorized, "SESSION_INVALID",
                "Tu sesión ya no es válida. Inicia sesión nuevamente.", null);
        }

        if (session.ExpiresAtUtc <= now)
        {
            session.IsRevoked = true;
            session.RevokedAtUtc = now;
            session.RevocationReason = "Expired";
            await sessions.SaveChangesAsync(ct);

            return new AuthServiceResult<AuthUserDto>(
                false, StatusCodes.Status401Unauthorized, "SESSION_EXPIRED",
                "Tu sesión ha expirado por inactividad. Vuelve a iniciar sesión.", null);
        }

        session.LastActivityAtUtc = now;
        if (_options.SlidingExpiration)
        {
            session.ExpiresAtUtc = now.AddMinutes(_options.SessionLifetimeMinutes);
        }
        await sessions.SaveChangesAsync(ct);

        return new AuthServiceResult<AuthUserDto>(
            true,
            StatusCodes.Status200OK,
            null,
            null,
            MapUserDto(session.User, session, regenerated: false));
    }

    public async Task<bool> LogoutAsync(
        string? rawSessionToken,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawSessionToken))
        {
            return false;
        }

        var tokenHash = crypto.ComputeTokenHash(rawSessionToken);
        var session = await sessions.GetByTokenHashAsync(tokenHash, ct);
        if (session is null)
        {
            return false;
        }

        session.IsRevoked = true;
        session.RevokedAtUtc = DateTime.UtcNow;
        session.RevocationReason = "UserLogout";

        await users.AddAuditLogAsync(new AuthAuditLog
        {
            UserId = session.UserId,
            EventType = "LOGOUT",
            Detail = "Sesión cerrada y revocada en base de datos.",
            IpAddress = ipAddress
        }, ct);

        await sessions.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ExpireSessionNowAsync(string? rawSessionToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rawSessionToken))
        {
            return false;
        }

        var tokenHash = crypto.ComputeTokenHash(rawSessionToken);
        var session = await sessions.GetByTokenHashAsync(tokenHash, ct);
        if (session is null)
        {
            return false;
        }

        session.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-5);
        await sessions.SaveChangesAsync(ct);
        return true;
    }

    public Task<int> GetActiveSessionsCountAsync(int userId, CancellationToken ct = default) =>
        sessions.CountActiveByUserIdAsync(userId, DateTime.UtcNow, ct);

    private async Task<(string RawToken, UserSession Session)> IssueNewSessionAsync(
        User user,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rawToken = crypto.GenerateSecureSessionToken();
        var session = new UserSession
        {
            UserId = user.Id,
            SessionTokenHash = crypto.ComputeTokenHash(rawToken),
            IpAddress = ipAddress,
            UserAgent = userAgent?.Length > 300 ? userAgent[..300] : userAgent,
            CreatedAtUtc = now,
            LastActivityAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(_options.SessionLifetimeMinutes),
            IsRevoked = false
        };

        await sessions.AddAsync(session, ct);
        await sessions.SaveChangesAsync(ct);
        return (rawToken, session);
    }

    private static AuthUserDto MapUserDto(User user, UserSession session, bool regenerated) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            session.ExpiresAtUtc,
            session.SessionTokenHash[..12],
            regenerated);
}
