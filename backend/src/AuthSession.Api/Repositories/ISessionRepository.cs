using AuthSession.Api.Models;

namespace AuthSession.Api.Repositories;

public interface ISessionRepository
{
    Task<UserSession?> GetActiveByTokenHashAsync(string tokenHash, DateTime nowUtc, CancellationToken ct = default);
    Task<UserSession?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task<int> CountActiveByUserIdAsync(int userId, DateTime nowUtc, CancellationToken ct = default);
    Task AddAsync(UserSession session, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
