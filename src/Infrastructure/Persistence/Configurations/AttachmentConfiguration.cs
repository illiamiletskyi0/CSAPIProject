using Domain.Attachments;
using Domain.Pets;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(x => x.Value, x => new AttachmentId(x));

        builder.Property(x => x.PetId)
            .HasConversion(x => x.Value, x => new PetId(x))
            .IsRequired();

        builder.HasIndex(x => x.PetId);

        builder.HasOne(x => x.Pet)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.OriginalName)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.Property(x => x.StoragePath)
            .HasColumnType("varchar(500)")
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasColumnType("varchar(100)")
            .IsRequired();

        builder.Property(x => x.SizeBytes)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasConversion(new DateTimeUtcConverter())
            .HasDefaultValueSql("timezone('utc', now())")
            .IsRequired();
    }
}