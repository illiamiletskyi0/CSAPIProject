using Domain.Owners;
using Domain.Pets;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new PetId(x));

        builder.Property(x => x.Title)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.HasIndex(x => x.Title)
            .IsUnique();

        builder.Property(x => x.OwnerId)
            .HasConversion(x => x.Value, x => new OwnerId(x))
            .IsRequired();

        builder.HasIndex(x => x.OwnerId);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(x => x.Categories);

        builder.Property(x => x.MicrochipId)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.HasIndex(x => x.MicrochipId)
            .IsUnique();

        builder.Property(x => x.Description)
            .HasColumnType("varchar(500)")
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.Property(x => x.Species)
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();

        builder.Property(x => x.AgeYears)
            .IsRequired();

        builder.Property(x => x.IsVaccinated)
            .IsRequired();

        builder.OwnsOne(x => x.Attributes, attributes =>
        {
            attributes.ToJson();

            attributes.Property(x => x.Breed)
                .HasJsonPropertyName("breed");

            attributes.Property(x => x.WeightKg)
                .HasJsonPropertyName("weight_kg");

            attributes.Property(x => x.Allergies)
                .HasJsonPropertyName("allergies");
        });

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasConversion(new DateTimeUtcConverter());
    }
}
