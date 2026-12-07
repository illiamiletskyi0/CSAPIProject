namespace Domain.Pets;

public record PetAttributes(string? Breed, decimal? WeightKg, string? Allergies)
{
    public static PetAttributes Empty() => new(null, null, null);
}
