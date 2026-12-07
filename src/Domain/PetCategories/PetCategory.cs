namespace Domain.PetCategories;

public class PetCategory
{
    public PetCategoryId Id { get; private set; } = PetCategoryId.Empty();
    public string Name { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private PetCategory()
    {
    }

    private PetCategory(
        PetCategoryId id,
        string name,
        DateTime createdAt)
    {
        Id = id;
        Name = name;
        CreatedAt = createdAt;
    }

    public static PetCategory New(
        PetCategoryId id,
        string name)
    {
        Validate(id, name);

        return new PetCategory(id, name, DateTime.UtcNow);
    }

    public void Rename(string name)
    {
        Validate(Id, name);
        Name = name;
    }

    private static void Validate(PetCategoryId id, string name)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Pet category id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > 255)
        {
            throw new ArgumentException(
                "Name must contain between 1 and 255 characters.",
                nameof(name));
        }
    }
}
