using Domain.PetCategories;

namespace Domain.Pets;

public class PetCategoryLink
{
    public PetId PetId { get; private set; } = PetId.Empty();
    public Pet Pet { get; private set; } = null!;
    public PetCategoryId PetCategoryId { get; private set; } = PetCategoryId.Empty();
    public PetCategory PetCategory { get; private set; } = null!;

    private PetCategoryLink()
    {
    }

    public PetCategoryLink(PetId petId, PetCategory petCategory)
    {
        PetId = petId;
        PetCategoryId = petCategory.Id;
        PetCategory = petCategory;
    }
}
