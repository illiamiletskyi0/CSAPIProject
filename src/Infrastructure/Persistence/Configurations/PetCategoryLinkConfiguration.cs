using Domain.PetCategories;
using Domain.Pets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PetCategoryLinkConfiguration : IEntityTypeConfiguration<PetCategoryLink>
{
    public void Configure(EntityTypeBuilder<PetCategoryLink> builder)
    {
        builder.ToTable("pet_category_links");

        builder.HasKey(x => new { x.PetId, x.PetCategoryId });

        builder.Property(x => x.PetId)
            .HasConversion(x => x.Value, x => new PetId(x));

        builder.Property(x => x.PetCategoryId)
            .HasConversion(x => x.Value, x => new PetCategoryId(x));

        builder.HasOne(x => x.Pet)
            .WithMany(x => x.CategoryLinks)
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PetCategory)
            .WithMany()
            .HasForeignKey(x => x.PetCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
