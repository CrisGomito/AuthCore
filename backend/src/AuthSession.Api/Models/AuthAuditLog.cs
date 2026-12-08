using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthSession.Api.Models;

[Table("AuthAuditLogs")]
public class AuthAuditLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    public int? UserId { get; set; }

    [Required]
    [StringLength(60)]
    [Column(TypeName = "nvarchar(60)")]
    public string EventType { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    [Column(TypeName = "nvarchar(250)")]
    public string Detail { get; set; } = string.Empty;

    [StringLength(64)]
    [Column(TypeName = "nvarchar(64)")]
    public string? IpAddress { get; set; }

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }
}
