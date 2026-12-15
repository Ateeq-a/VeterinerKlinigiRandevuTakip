
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Clinic> Clinics { get; set; }
        public DbSet<Veterinarian> Veterinarians { get; set; }
        public DbSet<Pet> Pets { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<VaccineRecord> VaccineRecords { get; set; }

        public DbSet<ClinicWorkingHour> ClinicWorkingHours { get; set; }
        public DbSet<VeterinarianAvailability> VeterinarianAvailabilities { get; set; }
        public DbSet<VeterinarianService> VeterinarianServices { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Decimal precision
            builder.Entity<Appointment>()
                .Property(a => a.Price)
                .HasPrecision(18, 2);

            builder.Entity<Pet>()
                .Property(p => p.WeightKg)
                .HasPrecision(8, 2);

            builder.Entity<Service>()
                .Property(s => s.Price)
                .HasPrecision(18, 2);

            // Veterinarian - Clinic
            builder.Entity<Veterinarian>()
                .HasOne(v => v.Clinic)
                .WithMany()
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            // Service - Clinic
            builder.Entity<Service>()
                .HasOne(s => s.Clinic)
                .WithMany()
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            // Pet - Owner
            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment - Pet
            builder.Entity<Appointment>()
                .HasOne(a => a.Pet)
                .WithMany()
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment - Veterinarian
            builder.Entity<Appointment>()
                .HasOne(a => a.Veterinarian)
                .WithMany()
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment - Service
            builder.Entity<Appointment>()
                .HasOne(a => a.Service)
                .WithMany()
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // VaccineRecord - Pet
            builder.Entity<VaccineRecord>()
                .HasOne(v => v.Pet)
                .WithMany()
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            // ClinicWorkingHour - Clinic
            builder.Entity<ClinicWorkingHour>()
                .HasOne(h => h.Clinic)
                .WithMany()
                .HasForeignKey(h => h.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            // VeterinarianAvailability - Veterinarian
            builder.Entity<VeterinarianAvailability>()
                .HasOne(a => a.Veterinarian)
                .WithMany()
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            // VeterinarianService - Veterinarian
            builder.Entity<VeterinarianService>()
                .HasOne(vs => vs.Veterinarian)
                .WithMany()
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            // VeterinarianService - Service
            builder.Entity<VeterinarianService>()
                .HasOne(vs => vs.Service)
                .WithMany()
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate veterinarian-service assignments
            builder.Entity<VeterinarianService>()
                .HasIndex(vs => new { vs.VeterinarianId, vs.ServiceId })
                .IsUnique();
        }
    }
}
