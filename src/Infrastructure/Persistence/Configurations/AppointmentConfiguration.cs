using Domain.Appointments;
using Domain.Pets;
using Domain.Veterinarians;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new AppointmentId(x));

        builder.Property(x => x.PetId)
            .HasConversion(x => x.Value, x => new PetId(x))
            .IsRequired();

        builder.Property(x => x.VeterinarianId)
            .HasConversion(x => x.Value, x => new VeterinarianId(x))
            .IsRequired();

        builder.Property(x => x.ScheduledAt)
            .HasConversion(new DateTimeUtcConverter())
            .IsRequired();

        builder.Property(x => x.DurationMinutes)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasColumnType("varchar(32)")
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasColumnType("varchar(500)")
            .IsRequired();

        builder.Property(x => x.Notes)
            .HasColumnType("varchar(2000)");

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasConversion(new DateTimeUtcConverter());

        builder.HasOne(x => x.Pet)
            .WithMany()
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Veterinarian)
            .WithMany()
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.PetId);
        builder.HasIndex(x => x.VeterinarianId);
        builder.HasIndex(x => x.ScheduledAt);
    }
}
