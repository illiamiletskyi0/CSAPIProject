using Domain.Appointments;
using Domain.MedicalRecords;
using Domain.Pets;
using Domain.Veterinarians;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class MedicalRecordConfiguration
    : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("medical_records");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new MedicalRecordId(x));

        builder.Property(x => x.PetId)
            .HasConversion(x => x.Value, x => new PetId(x))
            .IsRequired();

        builder.Property(x => x.AppointmentId)
            .HasConversion(
                x => x == null ? (Guid?)null : x.Value,
                x => x == null ? (AppointmentId?)null : new AppointmentId(x.Value));

        builder.Property(x => x.VeterinarianId)
            .HasConversion(x => x.Value, x => new VeterinarianId(x))
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<string>()
            .HasColumnType("varchar(32)")
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnType("varchar(2000)")
            .IsRequired();

        builder.Property(x => x.RecordedAt)
            .HasConversion(new DateTimeUtcConverter())
            .IsRequired();

        builder.Property(x => x.NextDueAt)
            .HasConversion(new DateTimeUtcConverter());

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasConversion(new DateTimeUtcConverter());

        builder.HasOne(x => x.Pet)
            .WithMany(x => x.MedicalRecords)
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Appointment)
            .WithMany(x => x.MedicalRecords)
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Veterinarian)
            .WithMany(x => x.MedicalRecords)
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.PetId);
        builder.HasIndex(x => x.AppointmentId);
        builder.HasIndex(x => x.VeterinarianId);
        builder.HasIndex(x => x.RecordedAt);
        builder.HasIndex(x => x.Type);
    }
}
