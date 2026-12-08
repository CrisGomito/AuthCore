using AuthSession.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthSession.Api.Data;

public class AuthSessionDbContext(DbContextOptions<AuthSessionDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<AuthAuditLog> AuthAuditLogs => Set<AuthAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Role).HasDefaultValue("User");
            entity.Property(u => u.IsActive).HasDefaultValue(true);
            entity.Property(u => u.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.Property(s => s.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(s => s.LastActivityAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(s => s.User)
                .WithMany(u => u.Sessions)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuthAuditLog>(entity =>
        {
            entity.Property(a => a.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(a => a.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
