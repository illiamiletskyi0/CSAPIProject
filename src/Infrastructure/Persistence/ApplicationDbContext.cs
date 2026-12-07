using System.Reflection;
using Domain.Appointments;
using Domain.Attachments;
using Domain.MedicalRecords;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using Domain.Veterinarians;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Pet> Pets { get; init; }
    public DbSet<Owner> Owners { get; init; }
    public DbSet<PetCategory> PetCategories { get; init; }
    public DbSet<Attachment> Attachments { get; init; }
    public DbSet<Veterinarian> Veterinarians { get; init; }
    public DbSet<Appointment> Appointments { get; init; }
    public DbSet<MedicalRecord> MedicalRecords { get; init; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}