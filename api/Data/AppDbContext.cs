using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<AppUserRole> UserRoles => Set<AppUserRole>();
    public DbSet<DynamicEntity> Entities => Set<DynamicEntity>();
    public DbSet<DynamicField> Fields => Set<DynamicField>();
    public DbSet<Record> Records => Set<Record>();
    public DbSet<RecordValue> RecordValues => Set<RecordValue>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<NetworkFloorMap> NetworkFloorMaps => Set<NetworkFloorMap>();
    public DbSet<NetworkAccessPoint> NetworkAccessPoints => Set<NetworkAccessPoint>();
    public DbSet<NetworkRack> NetworkRacks => Set<NetworkRack>();
    public DbSet<NetworkSwitch> NetworkSwitches => Set<NetworkSwitch>();
    public DbSet<UpsUnit> UpsUnits => Set<UpsUnit>();
    public DbSet<SatoPrinter> SatoPrinters => Set<SatoPrinter>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.FullName).HasMaxLength(200);
        });

        b.Entity<AppRole>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });

        b.Entity<AppUserRole>(e =>
        {
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        });

        // Iteration 1: per-user page permissions. One row per (user, key); row = view,
        // CanWrite = write. Admin-role users never get rows (implicit full access), so this
        // table can never lock an Admin out. Unique index: one row per user per key.
        b.Entity<UserPermission>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.PermissionKey }).IsUnique();
            e.Property(x => x.PermissionKey).HasMaxLength(50).IsRequired();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<DynamicEntity>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.DisplayField).HasMaxLength(100);
        });

        b.Entity<DynamicField>(e =>
        {
            e.HasIndex(x => new { x.EntityId, x.Name }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Label).HasMaxLength(200).IsRequired();
            e.Property(x => x.DefaultValue).HasMaxLength(400);
            e.Property(x => x.OptionsJson).HasMaxLength(2000);
            e.Property(x => x.LookupDisplayField).HasMaxLength(100);
            e.HasOne(x => x.Entity).WithMany(en => en.Fields).HasForeignKey(x => x.EntityId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Record>(e =>
        {
            e.HasIndex(x => new { x.EntityId, x.IsDeleted });
            e.Property(x => x.CreatedBy).HasMaxLength(100);
            e.Property(x => x.UpdatedBy).HasMaxLength(100);
            e.HasOne(x => x.Entity).WithMany(en => en.Records).HasForeignKey(x => x.EntityId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<RecordValue>(e =>
        {
            e.HasIndex(x => new { x.RecordId, x.FieldId }).IsUnique();
            e.HasOne(x => x.Record).WithMany(r => r.Values).HasForeignKey(x => x.RecordId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Field).WithMany().HasForeignKey(x => x.FieldId).OnDelete(DeleteBehavior.Restrict);

            // Money/quantity precision must be explicit. SQL Server default decimal(18,2)
            // would silently truncate and rounds monetary values to 2 dp — unacceptable
            // for an inventory/transaction app.
            e.Property(x => x.NumberValue).HasPrecision(18, 4);
        });

        b.Entity<NetworkFloorMap>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Scope).HasMaxLength(16).IsRequired().HasDefaultValue("both");
            e.Property(x => x.ImageContentType).HasMaxLength(30).IsRequired();
            e.Property(x => x.ImageBytes).HasColumnType("varbinary(max)").IsRequired();
        });
        b.Entity<NetworkAccessPoint>(e =>
        {
            e.HasOne(x => x.FloorMap).WithMany(x => x.AccessPoints)
                .HasForeignKey(x => x.FloorMapId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.FloorMapId);
            e.Property(x => x.Hostname).HasMaxLength(160).IsRequired();
            e.Property(x => x.IpAddress).HasMaxLength(45).IsRequired();
            // Default '' so the migration can add the column to rows that predate it.
            e.Property(x => x.BrandModel).HasMaxLength(120).IsRequired().HasDefaultValue(string.Empty);
            e.Property(x => x.Position).HasMaxLength(200).IsRequired();
            e.Property(x => x.ApType).HasMaxLength(12).HasDefaultValue("primary").IsRequired();
        });

        b.Entity<NetworkRack>(e =>
        {
            e.HasOne(x => x.FloorMap).WithMany()
                .HasForeignKey(x => x.FloorMapId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.FloorMapId);
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300);
        });
        b.Entity<NetworkSwitch>(e =>
        {
            e.HasOne(x => x.Rack).WithMany(x => x.Switches)
                .HasForeignKey(x => x.RackId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.RackId);
            e.Property(x => x.IpAddress).HasMaxLength(45).IsRequired();
            e.Property(x => x.Hostname).HasMaxLength(160);
            e.Property(x => x.Position).HasMaxLength(100);
            // Default '' so the migration can add the column to racks that predate it.
            e.Property(x => x.Model).HasMaxLength(120).IsRequired().HasDefaultValue(string.Empty);
            e.Property(x => x.SerialNumber).HasMaxLength(32).IsRequired().HasDefaultValue(string.Empty);
        });
        b.Entity<AuditEntry>(e =>
        {
            // The Log Audit page always reads newest-first with a date filter, so the
            // composite index carries both keys. Without it this table degrades to a
            // clustered scan the first time it holds more than a few thousand rows.
            e.HasIndex(x => new { x.CreatedAt });
            e.HasIndex(x => new { x.Username, x.CreatedAt });
            e.HasIndex(x => new { x.Action, x.CreatedAt });
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.Action).HasMaxLength(40).IsRequired();
            e.Property(x => x.Target).HasMaxLength(120).IsRequired();
            e.Property(x => x.TargetId).HasMaxLength(40);
            e.Property(x => x.Summary).HasMaxLength(500).IsRequired();
            e.Property(x => x.DetailsJson).HasMaxLength(2000);
            e.Property(x => x.IpAddress).HasMaxLength(60);
        });
    }
}
