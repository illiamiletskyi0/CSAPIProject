using Domain.Veterinarians;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class VeterinarianConfiguration : IEntityTypeConfiguration<Veterinarian>
{
    public void Configure(EntityTypeBuilder<Veterinarian> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new VeterinarianId(x));

        builder.Property(x => x.FullName)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.Property(x => x.Phone)
            .HasColumnType("varchar(50)")
            .IsRequired();

        builder.Property(x => x.Email)
            .HasColumnType("varchar(255)");

        builder.Property(x => x.ExternalUserId)
            .HasColumnType("varchar(255)");

        builder.Property(x => x.Address)
            .HasColumnType("varchar(500)");

        builder.Property(x => x.Notes)
            .HasColumnType("varchar(2000)");

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasConversion(new DateTimeUtcConverter());

        builder.HasIndex(x => x.Phone);
        builder.HasIndex(x => x.ExternalUserId).IsUnique();
        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("\"email\" IS NOT NULL");
    }
}
