using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace AuthSession.Api.Models;

[Table("UserSessions")]
[Index(nameof(SessionTokenHash), IsUnique = true, Name = "IX_UserSessions_TokenHash_Unique")]
[Index(nameof(UserId), nameof(IsRevoked), Name = "IX_UserSessions_UserId_IsRevoked")]
public class UserSession
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [Required]
    [MaxLength(128)]
    [Column(TypeName = "nvarchar(128)")]
    public string SessionTokenHash { get; set; } = string.Empty;

    [StringLength(64)]
    [Column(TypeName = "nvarchar(64)")]
    public string? IpAddress { get; set; }

    [StringLength(300)]
    [Column(TypeName = "nvarchar(300)")]
    public string? UserAgent { get; set; }

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime ExpiresAtUtc { get; set; }

    [Required]
    public bool IsRevoked { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    [StringLength(120)]
    [Column(TypeName = "nvarchar(120)")]
    public string? RevocationReason { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;
}
