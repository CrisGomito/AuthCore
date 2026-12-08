using System.ComponentModel.DataAnnotations;

namespace AuthSession.Api.DTOs;

public sealed record LoginRequestDto
{
    [Required(ErrorMessage = "El correo electrónico es requerido.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [StringLength(160)]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es requerida.")]
    [StringLength(128, MinimumLength = 6, ErrorMessage = "La contraseña debe tener entre 6 y 128 caracteres.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record RegisterRequestDto
{
    [Required(ErrorMessage = "El nombre completo es requerido.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string FullName { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es requerido.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [StringLength(160)]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es requerida.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Password { get; init; } = string.Empty;

    [RegularExpression("^(User|Admin)$", ErrorMessage = "El rol permitido es User o Admin.")]
    public string Role { get; init; } = "User";
}

public sealed record AuthUserDto(
    int Id,
    string FullName,
    string Email,
    string Role,
    DateTime SessionExpiresAtUtc,
    string SessionFingerprint,
    bool SessionRegenerated
);

public sealed record ProtectedDashboardDto(
    string Message,
    string AuthenticatedAs,
    string Role,
    DateTime ServerTimeUtc,
    DateTime SessionExpiresAtUtc,
    int ActiveSessionsCount
);
