using Microsoft.EntityFrameworkCore;
using MyAdminExplorer.Models;

namespace SentinelPath.Core.Storage;

internal sealed class ProfileDb(DbContextOptions<ProfileDb> options) : DbContext(options)
{
    internal DbSet<User> Users => Set<User>();
    internal DbSet<AuditRow> Events => Set<AuditRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var users = modelBuilder.Entity<User>();
        users.ToTable("Users", table => table.HasCheckConstraint("CK_Users_Role", "Role IN (0, 1)"));
        users.HasKey(user => user.Login);
        users.Property(user => user.Password).HasColumnName("PasswordHash").IsRequired();
        users.Property(user => user.Signature).IsRequired();
        users.Property(user => user.AdminEnvelope).IsRequired();
        users.PrimitiveCollection(user => user.ForbiddenList).IsRequired();

        var events = modelBuilder.Entity<AuditRow>();
        events.ToTable("Audit");
        events.HasKey(row => row.Id);
        events.Property(row => row.Actor).IsRequired();
        events.Property(row => row.Action).IsRequired();
        events.Property(row => row.Target).IsRequired();
    }
}

internal sealed class AuditRow
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string Actor { get; set; }
    public string Action { get; set; }
    public string Target { get; set; }
}
