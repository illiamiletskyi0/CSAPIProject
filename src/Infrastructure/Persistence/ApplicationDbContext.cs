using System.Reflection;
using Domain.Owners;
using Domain.PetCategories;
using Domain.Pets;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Pet> Pets { get; init; }
    public DbSet<Owner> Owners { get; init; }
    public DbSet<PetCategory> PetCategories { get; init; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}