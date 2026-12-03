using Domain.Pets;

namespace Api.Dtos;

public record PetDto(
    Guid Id,
    string Title,
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetAttributes Attributes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static PetDto FromDomainModel(Pet pet)
        => new(
            pet.Id.Value,
            pet.Title,
            pet.MicrochipId,
            pet.Description,
            pet.Name,
            pet.Species,
            pet.AgeYears,
            pet.IsVaccinated,
            pet.Attributes,
            pet.CreatedAt,
            pet.UpdatedAt);
}

public record CreatePetDto(
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetAttributes? Attributes = null,
    string? Title = null);

public record UpdatePetDto(
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetAttributes? Attributes = null,
    string? Title = null);

public record SearchPetDto(
    string? MicrochipId = null,
    string? Name = null,
    Species? Species = null,
    int? AgeYearsFrom = null,
    int? AgeYearsTo = null,
    bool? IsVaccinated = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null);
