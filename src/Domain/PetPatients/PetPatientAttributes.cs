namespace Domain.PetPatients;

public record PetPatientAttributes(string? Breed, decimal? WeightKg, string? Allergies)
{
    public static PetPatientAttributes Empty() => new(null, null, null);
}
