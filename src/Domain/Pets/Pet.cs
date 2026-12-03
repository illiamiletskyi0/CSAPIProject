namespace Domain.Pets;

public class Pet
{
    public PetId Id { get; private set; } = PetId.Empty();
    public string Title { get; private set; } = string.Empty;
    public string MicrochipId { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Species Species { get; private set; }
    public int AgeYears { get; private set; }
    public bool IsVaccinated { get; private set; }
    public PetAttributes Attributes { get; private set; } = PetAttributes.Empty();
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Pet()
    {
    }

    private Pet(
        PetId id,
        string title,
        string microchipId,
        string description,
        string name,
        Species species,
        int ageYears,
        bool isVaccinated,
        PetAttributes attributes,
        DateTime createdAt,
        DateTime? updatedAt)
    {
        Id = id;
        Title = title;
        MicrochipId = microchipId;
        Description = description;
        Name = name;
        Species = species;
        AgeYears = ageYears;
        IsVaccinated = isVaccinated;
        Attributes = attributes;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Pet New(
        PetId id,
        string title,
        string microchipId,
        string description,
        string name,
        Species species,
        int ageYears,
        bool isVaccinated,
        PetAttributes? attributes = null)
    {
        Validate(id, title, microchipId, description, name, species, ageYears);

        return new Pet(
            id,
            title,
            microchipId,
            description,
            name,
            species,
            ageYears,
            isVaccinated,
            attributes ?? PetAttributes.Empty(),
            DateTime.UtcNow,
            null);
    }

    public void UpdateDetails(
        string title,
        string microchipId,
        string description,
        string name,
        Species species,
        int ageYears,
        bool isVaccinated,
        PetAttributes? attributes = null)
    {
        Validate(Id, title, microchipId, description, name, species, ageYears);

        Title = title;
        MicrochipId = microchipId;
        Description = description;
        Name = name;
        Species = species;
        AgeYears = ageYears;
        IsVaccinated = isVaccinated;
        Attributes = attributes ?? PetAttributes.Empty();
        UpdatedAt = DateTime.UtcNow;
    }

    private static void Validate(
        PetId id,
        string title,
        string microchipId,
        string description,
        string name,
        Species species,
        int ageYears)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Pet id cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length is < 3 or > 255)
        {
            throw new ArgumentException(
                "Title must contain between 3 and 255 characters.",
                nameof(title));
        }

        if (string.IsNullOrWhiteSpace(microchipId) || microchipId.Length is < 3 or > 255)
        {
            throw new ArgumentException(
                "Microchip id must contain between 3 and 255 characters.",
                nameof(microchipId));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length is < 3 or > 500)
        {
            throw new ArgumentException(
                "Description must contain between 3 and 500 characters.",
                nameof(description));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > 255)
        {
            throw new ArgumentException(
                "Name must contain between 1 and 255 characters.",
                nameof(name));
        }

        if (!Enum.IsDefined(species))
        {
            throw new ArgumentException("Species is not defined.", nameof(species));
        }

        if (ageYears is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ageYears),
                ageYears,
                "Age must be between 1 and 100 years.");
        }
    }
}
