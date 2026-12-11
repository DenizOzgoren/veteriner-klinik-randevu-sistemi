using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetCare.Models;

namespace VetCare.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    public DbSet<Clinic> Clinics { get; set; }

    public DbSet<ClinicWorkingHour> ClinicWorkingHours { get; set; }

    public DbSet<Service> Services { get; set; }

    public DbSet<Veterinarian> Veterinarians { get; set; }

    public DbSet<VeterinarianService> VeterinarianServices { get; set; }

    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities { get; set; }

    public DbSet<Pet> Pets { get; set; }

    public DbSet<Vaccination> Vaccinations { get; set; }

    public DbSet<Appointment> Appointments { get; set; }

    public DbSet<ExaminationNote> ExaminationNotes { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Klinik ve calisma saatleri iliskisi
        builder.Entity<ClinicWorkingHour>()
            .HasOne(x => x.Clinic)
            .WithMany()
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bir klinik icin ayni gun iki kez tanimlanamaz
        builder.Entity<ClinicWorkingHour>()
            .HasIndex(x => new { x.ClinicId, x.Day })
            .IsUnique();

        // Klinik ve hizmet iliskisi
        builder.Entity<Service>()
            .HasOne(x => x.Clinic)
            .WithMany()
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // Klinik ve veteriner iliskisi
        builder.Entity<Veterinarian>()
            .HasOne(x => x.Clinic)
            .WithMany()
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner ve kullanici hesabi bire bir iliskisi
        builder.Entity<Veterinarian>()
            .HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<Veterinarian>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner-hizmet birlesik anahtari
        builder.Entity<VeterinarianService>()
            .HasKey(x => new
            {
                x.VeterinarianId,
                x.ServiceId
            });

        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Veterinarian)
            .WithMany()
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veteriner musaitlik saatleri
        builder.Entity<VeterinarianAvailability>()
            .HasOne(x => x.Veterinarian)
            .WithMany()
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan sahibi ve evcil hayvan iliskisi
        builder.Entity<Pet>()
            .HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Evcil hayvan ve asi kaydi iliskisi
        builder.Entity<Vaccination>()
            .HasOne(x => x.Pet)
            .WithMany()
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu ve evcil hayvan iliskisi
        builder.Entity<Appointment>()
            .HasOne(x => x.Pet)
            .WithMany()
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu ve veteriner iliskisi
        builder.Entity<Appointment>()
            .HasOne(x => x.Veterinarian)
            .WithMany()
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu ve hizmet iliskisi
        builder.Entity<Appointment>()
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu sorgularini hizlandiran indeks
        builder.Entity<Appointment>()
            .HasIndex(x => new
            {
                x.VeterinarianId,
                x.StartTime,
                x.EndTime
            });

        // Randevu ve muayene notu bire bir iliskisi
        builder.Entity<ExaminationNote>()
            .HasOne(x => x.Appointment)
            .WithOne()
            .HasForeignKey<ExaminationNote>(
                x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
