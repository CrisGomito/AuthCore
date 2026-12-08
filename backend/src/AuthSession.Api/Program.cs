using AuthSession.Api.Data;
using AuthSession.Api.Middleware;
using AuthSession.Api.Options;
using AuthSession.Api.Repositories;
using AuthSession.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("cn")
    ?? throw new InvalidOperationException("Connection string 'cn' not found.");

builder.Services.AddDbContext<AuthSessionDbContext>(options =>
    options.UseSqlServer(connectionString));

// Opciones tipadas sin secretos hardcodeados
builder.Services.Configure<AuthCookieOptions>(
    builder.Configuration.GetSection(AuthCookieOptions.SectionName));

// Capa de Repositorios (DI)
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();

// Capa de Servicios (DI)
builder.Services.AddScoped<IPasswordHashService, PasswordHashService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Protección Antiforgery / CSRF nativa de ASP.NET Core
var cookieSettings = builder.Configuration
    .GetSection(AuthCookieOptions.SectionName)
    .Get<AuthCookieOptions>() ?? new AuthCookieOptions();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = cookieSettings.XsrfHeaderName;
    options.Cookie.Name = "AuthSession.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.None;
});

// CORS estricto con soporte de cookies (AllowCredentials nunca se combina con AllowAnyOrigin)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200", "https://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Manejo global de errores (ProblemDetails 400/401/403/500)
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AngularClient");

// Validación de sesión HttpOnly y protección CSRF/XSRF en peticiones mutantes
app.UseMiddleware<CsrfValidationMiddleware>();
app.UseMiddleware<SessionAuthenticationMiddleware>();

app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
