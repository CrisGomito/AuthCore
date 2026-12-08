using AuthSession.Api.Models;

namespace AuthSession.Api.Services;

public interface IPasswordHashService
{
    string HashPassword(User user, string plainPassword);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
    string GenerateSecureSessionToken();
    string ComputeTokenHash(string rawToken);
}
