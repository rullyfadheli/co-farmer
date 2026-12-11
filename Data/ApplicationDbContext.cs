using CoFarmer.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<FarmProject> FarmProjects => Set<FarmProject>();
    public DbSet<ScanLog> ScanLogs => Set<ScanLog>();
    public DbSet<MaintenanceSchedule> MaintenanceSchedules => Set<MaintenanceSchedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User Indexes
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.TelegramChatId).IsUnique();
            entity.HasIndex(u => u.TelegramPairingCode).IsUnique();
        });

        // FarmProject Configuration
        modelBuilder.Entity<FarmProject>(entity =>
        {
            entity.Property(p => p.CropType).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(p => p.UserId);
        });

        // ScanLog Configuration
        modelBuilder.Entity<ScanLog>(entity =>
        {
            entity.Property(s => s.ScanMode).HasConversion<string>().HasMaxLength(30);
            entity.Property(s => s.SourceChannel).HasConversion<string>().HasMaxLength(15);
            entity.HasIndex(s => new { s.ProjectId, s.CreatedAt });
        });

        // MaintenanceSchedule Configuration
        modelBuilder.Entity<MaintenanceSchedule>(entity =>
        {
            entity.Property(m => m.Category).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(m => new { m.ProjectId, m.ScheduledDate });

            entity.HasOne(m => m.SourceScanLog)
                  .WithMany(s => s.GeneratedSchedules)
                  .HasForeignKey(m => m.SourceScanId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PlantScan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.FarmProject)
                  .WithMany()
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);
});
    }
}