using Microsoft.EntityFrameworkCore;
using ShippingPalletSystem.Models;

namespace ShippingPalletSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Pallet> Pallets { get; set; }
        public DbSet<LoadingRecord> LoadingRecords { get; set; }
        public DbSet<Employees> Employees { get; set; }
        public DbSet<Destination> Destinations { get; set; }  // ← TAMBAHAN BARU
        public DbSet<TransportationUnit> TransportationUnits { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Destination
            modelBuilder.Entity<Destination>(entity =>
            {
                entity.ToTable("Destinations", "dbo"); // ← FIXED: Nama tabel yang benar
                entity.HasKey(e => e.DestinationCode);

                entity.Property(e => e.DestinationCode)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.DestinationName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true);

                // Index untuk performance
                entity.HasIndex(e => e.IsActive);
                entity.HasIndex(e => e.DestinationName);
            });

            // Configure Employee
            modelBuilder.Entity<Employees>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.WindowsUserName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.FullName)
                    .HasMaxLength(200);

                entity.Property(e => e.BadgeNo)
                    .HasMaxLength(50);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                // Unique constraint
                entity.HasIndex(e => e.WindowsUserName)
                    .IsUnique();

                entity.HasIndex(e => e.BadgeNo);
            });

            // Configure Pallet
            modelBuilder.Entity<Pallet>(entity =>
            {
                entity.HasKey(e => e.PalletNo);

                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasDefaultValue("Open");

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                // Index
                entity.HasIndex(e => e.Status);

                // Relationship: Pallet -> Employee (CreatedBy)
                entity.HasOne(p => p.CreatedByEmployee)
                    .WithMany(e => e.CreatedPallets)
                    .HasForeignKey(p => p.CreatedByEmployeeId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Relationship: Pallet -> Employee (ClosedBy)
                entity.HasOne(p => p.ClosedByEmployee)
                    .WithMany(e => e.ClosedPallets)
                    .HasForeignKey(p => p.ClosedByEmployeeId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure LoadingRecord
            modelBuilder.Entity<LoadingRecord>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETDATE()");

                // Foreign Key: LoadingRecord -> Pallet
                entity.HasOne(e => e.Pallet)
                    .WithMany(p => p.LoadingRecords)
                    .HasForeignKey(e => e.PalletNo)
                    .OnDelete(DeleteBehavior.Restrict);

                // Foreign Key: LoadingRecord -> Employee
                entity.HasOne(lr => lr.Employee)
                    .WithMany(emp => emp.LoadingRecords)
                    .HasForeignKey(lr => lr.EmployeeId)
                    .OnDelete(DeleteBehavior.SetNull);

                // Indexes for performance
                entity.HasIndex(e => e.PalletNo);
                entity.HasIndex(e => e.BadgeNo);
                entity.HasIndex(e => e.CheckOutTime);
                entity.HasIndex(e => e.EmployeeId);
            });
        }
    }
}