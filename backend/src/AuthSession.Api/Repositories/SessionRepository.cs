using AuthSession.Api.Data;
using AuthSession.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSession.Api.Repositories;

public sealed class SessionRepository(AuthSessionDbContext db) : ISessionRepository
{
    public Task<UserSession?> GetActiveByTokenHashAsync(
        string tokenHash,
        DateTime nowUtc,
        CancellationToken ct = default) =>
        db.UserSessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(
                s => s.SessionTokenHash == tokenHash && !s.IsRevoked && s.ExpiresAtUtc > nowUtc,
                ct);

    public Task<UserSession?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.UserSessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.SessionTokenHash == tokenHash, ct);

    public Task<int> CountActiveByUserIdAsync(int userId, DateTime nowUtc, CancellationToken ct = default) =>
        db.UserSessions.CountAsync(
            s => s.UserId == userId && !s.IsRevoked && s.ExpiresAtUtc > nowUtc,
            ct);

    public async Task AddAsync(UserSession session, CancellationToken ct = default) =>
        await db.UserSessions.AddAsync(session, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
