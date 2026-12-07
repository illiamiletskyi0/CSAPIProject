namespace Domain.PetCategories;

public record PetCategoryId(Guid Value)
{
    public static PetCategoryId Empty() => new(Guid.Empty);
    public static PetCategoryId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
