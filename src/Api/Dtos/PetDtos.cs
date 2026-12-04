using Domain.Owners;
using Domain.Pets;

namespace Api.Dtos;

public record PetOwnerDto(
    Guid Id,
    string FullName,
    string Phone)
{
    public static PetOwnerDto FromDomainModel(Owner owner)
        => new(owner.Id.Value, owner.FullName, owner.Phone);
}

public record PetDto(
    Guid Id,
    string Title,
    PetOwnerDto Owner,
    IReadOnlyList<PetCategoryDto> Categories,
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
    {
        var owner = pet.Owner
            ?? throw new InvalidOperationException($"Owner for pet {pet.Id} was not loaded.");

        return new(
            pet.Id.Value,
            pet.Title,
            PetOwnerDto.FromDomainModel(owner),
            pet.Categories
                .OrderBy(x => x.Name)
                .Select(PetCategoryDto.FromDomainModel)
                .ToList(),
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
}

public record PetDetailsDto(
    Guid Id,
    string Title,
    PetOwnerDto Owner,
    IReadOnlyList<PetCategoryDto> Categories,
    IReadOnlyList<AttachmentDto> Attachments,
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
    public static PetDetailsDto FromDomainModel(Pet pet)
    {
        var owner = pet.Owner
            ?? throw new InvalidOperationException($"Owner for pet {pet.Id} was not loaded.");

        return new(
            pet.Id.Value,
            pet.Title,
            PetOwnerDto.FromDomainModel(owner),
            pet.Categories
                .OrderBy(x => x.Name)
                .Select(PetCategoryDto.FromDomainModel)
                .ToList(),
            pet.Attachments
                .OrderByDescending(x => x.CreatedAt)
                .Select(AttachmentDto.FromDomainModel)
                .ToList(),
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
}

public record CreatePetDto(
    Guid OwnerId,
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    IReadOnlyCollection<Guid> CategoryIds,
    PetAttributes? Attributes = null,
    string? Title = null);

public record UpdatePetDto(
    Guid OwnerId,
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    IReadOnlyCollection<Guid> CategoryIds,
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
