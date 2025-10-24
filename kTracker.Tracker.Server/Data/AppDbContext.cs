using kTracker.Tracker.Server.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace kTracker.Tracker.Server.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<EmployeeModel> Employees { get; set; }
        public DbSet<LocationModel> Locations { get; set; }
        public DbSet<CredentialModel> Credentials { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("public");
            modelBuilder.HasPostgresExtension("postgis");

            modelBuilder.Entity<CredentialModel>(entity =>
            {
                entity.HasIndex(c => c.Key).IsUnique();
                entity.Property(c => c.Key).IsRequired();
                entity.Property(c => c.Value).IsRequired();
            });

            modelBuilder.Entity<LocationModel>()
                .HasOne(l => l.Employee)
                .WithMany(e => e.Locations)
                .HasForeignKey(l => l.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<LocationModel>(entity =>
            {
                entity.Property(l => l.Latitude)
                    .HasColumnType("double precision")
                    .IsRequired();

                entity.Property(l => l.Longitude)
                    .HasColumnType("double precision")
                    .IsRequired();

                entity.Property(l => l.UpdateTime)
                    .HasColumnType("timestamp with time zone");
                
                entity.Property(l => l.GeoPoint)
                    .HasComputedColumnSql("ST_SetSRID(ST_MakePoint(\"Longitude\", \"Latitude\"), 4326)", stored: true);
                
                entity.HasIndex(l => l.GeoPoint).HasMethod("GIST");
                entity.HasIndex(l => l.UpdateTime);
                entity.HasIndex(l => l.EmployeeId);
            });
        }
    }
}
