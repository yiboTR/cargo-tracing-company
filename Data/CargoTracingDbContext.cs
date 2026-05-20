using CargoTracing.Models;
using Microsoft.EntityFrameworkCore;
using Route = CargoTracing.Models.Route;

namespace CargoTracing.Data
{
    public class CargoTracingDbContext : DbContext
    {
        public CargoTracingDbContext(DbContextOptions<CargoTracingDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<LogisticCompany> LogisticCompanies { get; set; }
        public DbSet<Shipment> Shipments { get; set; }
        public DbSet<ShipmentTracking> ShipmentTrackings { get; set; }
        public DbSet<Route> Routes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Shipment>()
                .HasOne(s => s.Sender)
                .WithMany(u => u.SentShipments)
                .HasForeignKey(s => s.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasOne(u => u.LogisticCompany)
                .WithMany(lc => lc.Employees)
                .HasForeignKey(u => u.LogisticCompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Shipment>()
                .HasOne(s => s.LogisticCompany)
                .WithMany(lc => lc.Shipments)
                .HasForeignKey(s => s.LogisticCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Route>()
                .HasOne(r => r.LogisticCompany)
                .WithMany(lc => lc.Routes)
                .HasForeignKey(r => r.LogisticCompanyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ShipmentTracking>()
                .HasOne(st => st.Shipment)
                .WithMany(s => s.TrackingHistory)
                .HasForeignKey(st => st.ShipmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique constraints
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Shipment>().HasIndex(s => s.TrackingNumber).IsUnique();

            // Seed Data
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LogisticCompany>().HasData(
                new LogisticCompany
                {
                    Id = 1,
                    CompanyName = "SwiftCargo Express",
                    TaxNumber = "1234567890",
                    Address = "123 Logistics Park, Industrial Zone",
                    City = "Istanbul",
                    Phone = "+90 212 555 0100",
                    Email = "info@swiftcargo.com",
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new LogisticCompany
                {
                    Id = 2,
                    CompanyName = "FastTrack Logistics",
                    TaxNumber = "9876543210",
                    Address = "456 Cargo Boulevard, Business District",
                    City = "Ankara",
                    Phone = "+90 312 555 0200",
                    Email = "contact@fasttrack.com",
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    FullName = "System Administrator",
                    Email = "admin@cargotracing.com",
                    Username = "admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new User
                {
                    Id = 2,
                    FullName = "John Doe",
                    Email = "user@cargotracing.com",
                    Username = "johndoe",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                    Role = UserRole.User,
                    Phone = "+90 555 111 2233",
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new User
                {
                    Id = 3,
                    FullName = "Cargo Manager",
                    Email = "manager@swiftcargo.com",
                    Username = "swiftmanager",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Logistic@123"),
                    Role = UserRole.LogisticCompany,
                    LogisticCompanyId = 1,
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );

            modelBuilder.Entity<Route>().HasData(
                new Route
                {
                    Id = 1,
                    OriginCity = "Istanbul",
                    DestinationCity = "Ankara",
                    BasePrice = 45.00m,
                    EstimatedDays = 1,
                    IsActive = true,
                    LogisticCompanyId = 1,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Route
                {
                    Id = 2,
                    OriginCity = "Ankara",
                    DestinationCity = "Istanbul",
                    BasePrice = 45.00m,
                    EstimatedDays = 1,
                    IsActive = true,
                    LogisticCompanyId = 1,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Route
                {
                    Id = 3,
                    OriginCity = "Istanbul",
                    DestinationCity = "Izmir",
                    BasePrice = 55.00m,
                    EstimatedDays = 2,
                    IsActive = true,
                    LogisticCompanyId = 2,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}
