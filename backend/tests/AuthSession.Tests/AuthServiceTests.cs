using AuthSession.Api.Data;
using AuthSession.Api.DTOs;
using AuthSession.Api.Options;
using AuthSession.Api.Repositories;
using AuthSession.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AuthSession.Tests;

public sealed class AuthServiceTests
{
    private static (AuthService Service, AuthSessionDbContext Db) CreateSut(int maxFailed = 3)
    {
        var dbOptions = new DbContextOptionsBuilder<AuthSessionDbContext>()
            .UseInMemoryDatabase($"AuthSessionTest_{Guid.NewGuid():N}")
            .Options;

        var db = new AuthSessionDbContext(dbOptions);
        var userRepo = new UserRepository(db);
        var sessionRepo = new SessionRepository(db);
        var crypto = new PasswordHashService();
        var cookieOpts = Microsoft.Extensions.Options.Options.Create(new AuthCookieOptions
        {
            SessionLifetimeMinutes = 30,
            MaxFailedAttempts = maxFailed,
            LockoutMinutes = 5
        });

        return (new AuthService(userRepo, sessionRepo, crypto, cookieOpts), db);
    }

    [Fact]
    public async Task RegisterAndLogin_ValidCredentials_RegeneratesSessionAndRevokesPrevious()
    {
        var (service, _) = CreateSut();

        var register = await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Ana Torres",
            Email = "ana@ejemplo.com",
            Password = "PasswordSeguro123!",
            Role = "User"
        }, "127.0.0.1", "xUnit");

        Assert.True(register.Succeeded);
        Assert.Equal(201, register.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(register.RawSessionToken));

        var login = await service.LoginAsync(new LoginRequestDto
        {
            Email = "ana@ejemplo.com",
            Password = "PasswordSeguro123!"
        }, register.RawSessionToken, "127.0.0.1", "xUnit");

        Assert.True(login.Succeeded);
        Assert.Equal(200, login.StatusCode);
        Assert.True(login.Data!.SessionRegenerated);
        Assert.NotEqual(register.RawSessionToken, login.RawSessionToken);

        // La sesión anterior debe estar revocada
        var oldCheck = await service.ValidateSessionAsync(register.RawSessionToken);
        Assert.False(oldCheck.Succeeded);
        Assert.Equal(401, oldCheck.StatusCode);

        // La nueva sesión debe ser válida
        var newCheck = await service.ValidateSessionAsync(login.RawSessionToken);
        Assert.True(newCheck.Succeeded);
        Assert.Equal("Ana Torres", newCheck.Data!.FullName);
    }

    [Fact]
    public async Task Login_InvalidPassword_Returns401AndLocksAfterMaxRetries()
    {
        var (service, _) = CreateSut(maxFailed: 3);

        await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Carlos Ruiz",
            Email = "carlos@ejemplo.com",
            Password = "PasswordSeguro123!"
        }, "127.0.0.1", "xUnit");

        for (var i = 0; i < 3; i++)
        {
            var attempt = await service.LoginAsync(new LoginRequestDto
            {
                Email = "carlos@ejemplo.com",
                Password = "WrongPassword!"
            }, null, "127.0.0.1", "xUnit");

            Assert.False(attempt.Succeeded);
            Assert.Equal(401, attempt.StatusCode);
        }

        // Cuarto intento debe estar bloqueado (429)
        var locked = await service.LoginAsync(new LoginRequestDto
        {
            Email = "carlos@ejemplo.com",
            Password = "PasswordSeguro123!"
        }, null, "127.0.0.1", "xUnit");

        Assert.False(locked.Succeeded);
        Assert.Equal(429, locked.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", locked.ErrorCode);
    }

    [Fact]
    public async Task ValidateSession_WhenExpired_Returns401SessionExpired()
    {
        var (service, _) = CreateSut();

        var register = await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Lucía Vega",
            Email = "lucia@ejemplo.com",
            Password = "PasswordSeguro123!"
        }, "127.0.0.1", "xUnit");

        var expiredOk = await service.ExpireSessionNowAsync(register.RawSessionToken);
        Assert.True(expiredOk);

        var check = await service.ValidateSessionAsync(register.RawSessionToken);
        Assert.False(check.Succeeded);
        Assert.Equal(401, check.StatusCode);
        Assert.Equal("SESSION_EXPIRED", check.ErrorCode);
    }

    [Fact]
    public async Task Logout_RevokesActiveSession()
    {
        var (service, _) = CreateSut();

        var register = await service.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Diego Lara",
            Email = "diego@ejemplo.com",
            Password = "PasswordSeguro123!"
        }, "127.0.0.1", "xUnit");

        var loggedOut = await service.LogoutAsync(register.RawSessionToken, "127.0.0.1");
        Assert.True(loggedOut);

        var check = await service.ValidateSessionAsync(register.RawSessionToken);
        Assert.False(check.Succeeded);
        Assert.Equal(401, check.StatusCode);
    }
}
