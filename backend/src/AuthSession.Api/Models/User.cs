using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace AuthSession.Api.Models;

[Table("Users")]
[Index(nameof(Email), IsUnique = true, Name = "IX_Users_Email_Unique")]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    [Column(TypeName = "nvarchar(100)")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
    [StringLength(160)]
    [Column(TypeName = "nvarchar(160)")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(512)]
    [Column(TypeName = "nvarchar(512)")]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [Column(TypeName = "nvarchar(30)")]
    public string Role { get; set; } = "User";

    [Required]
    public bool IsActive { get; set; } = true;

    [Range(0, 100)]
    public int FailedLoginAttempts { get; set; }

    public DateTime? LockoutEndUtc { get; set; }

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<UserSession> Sessions { get; set; } = [];
    public ICollection<AuthAuditLog> AuditLogs { get; set; } = [];
}
