using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace DbImageBuilder.Tooling.Cli;

public sealed class User
{
    public int Id { get; set; }

    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(200)]
    public string DisplayName { get; set; } = string.Empty;

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
}

public sealed class Role
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<UserRole> Users { get; set; } = new List<UserRole>();
}

public sealed class UserRole
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public sealed class AuditLog
{
    public long Id { get; set; }

    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ExampleDbContext : DbContext
{
    public ExampleDbContext(DbContextOptions<ExampleDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // USERS
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("USERS");

            b.HasKey(x => x.Id);

            b.Property(x => x.Email)
             .IsRequired()
             .HasMaxLength(200);

            b.HasIndex(x => x.Email).IsUnique();

            b.Property(x => x.DisplayName)
             .IsRequired()
             .HasMaxLength(200);

            b.Property(x => x.CreatedUtc)
             .IsRequired();
        });

        // ROLES
        modelBuilder.Entity<Role>(b =>
        {
            b.ToTable("ROLES");

            b.HasKey(x => x.Id);

            b.Property(x => x.Name)
             .IsRequired()
             .HasMaxLength(100);

            b.HasIndex(x => x.Name).IsUnique();
        });

        // USER_ROLES (many-to-many join)
        modelBuilder.Entity<UserRole>(b =>
        {
            b.ToTable("USER_ROLES");

            b.HasKey(x => new { x.UserId, x.RoleId });

            b.HasOne(x => x.User)
             .WithMany(x => x.Roles)
             .HasForeignKey(x => x.UserId);

            b.HasOne(x => x.Role)
             .WithMany(x => x.Users)
             .HasForeignKey(x => x.RoleId);
        });

        // AUDIT_LOGS
        modelBuilder.Entity<AuditLog>(b =>
        {
            b.ToTable("AUDIT_LOGS");

            b.HasKey(x => x.Id);

            b.Property(x => x.EventType)
             .IsRequired()
             .HasMaxLength(100);

            b.Property(x => x.Message)
             .IsRequired()
             .HasMaxLength(2000);

            b.Property(x => x.CreatedUtc)
             .IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }
}