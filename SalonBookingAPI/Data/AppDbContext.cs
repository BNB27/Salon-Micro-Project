using Microsoft.EntityFrameworkCore;
using SalonBookingAPI.Models;

namespace SalonBookingAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        
        public DbSet<User> Users { get; set; }
        public DbSet<Salon> Salons { get; set; }
        public DbSet<SalonService> SalonServices { get; set; }
        public DbSet<WorkingHours> WorkingHours { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Email).IsRequired();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Password).IsRequired();
                entity.Property(e => e.Role).HasDefaultValue("Customer");
                entity.Property(e => e.IsApproved).HasDefaultValue(true);
            });
            
            // Salon configuration
            modelBuilder.Entity<Salon>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Address).IsRequired().HasMaxLength(200);
                entity.HasOne(e => e.User)
                      .WithOne(u => u.Salon)
                      .HasForeignKey<Salon>(e => e.UserId);
            });
            
            // SalonService configuration
            modelBuilder.Entity<SalonService>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Price).HasPrecision(8, 2);
                entity.HasOne(e => e.Salon)
                      .WithMany(s => s.Services)
                      .HasForeignKey(e => e.SalonId);
            });
            
            // WorkingHours configuration
            modelBuilder.Entity<WorkingHours>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.Salon)
                      .WithMany(s => s.WorkingHours)
                      .HasForeignKey(e => e.SalonId);
            });
            
            // Appointment configuration
            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ServicePrice).HasPrecision(8, 2);
                entity.HasOne(e => e.Customer)
                      .WithMany(u => u.CustomerAppointments)
                      .HasForeignKey(e => e.CustomerId);
                entity.HasOne(e => e.Salon)
                      .WithMany(s => s.Appointments)
                      .HasForeignKey(e => e.SalonId);
                entity.HasOne(e => e.Service)
                      .WithMany(s => s.Appointments)
                      .HasForeignKey(e => e.ServiceId);
            });
            
            // Seed Admin User
            SeedData(modelBuilder);
        }
        
        private void SeedData(ModelBuilder modelBuilder)
        {
            // Hardcoded Admin User
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Name = "System Admin",
                    Email = "admin@salon.com",
                    Password = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    Role = "Admin",
                    IsApproved = true,
                    CreatedAt = new DateTime(2025, 9, 19)
                }
            );
        }
    }
}
