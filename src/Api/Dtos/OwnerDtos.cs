using Application.Owners;
using Domain.Owners;
using Domain.Pets;

namespace Api.Dtos;

public record OwnerDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static OwnerDto FromDomainModel(Owner owner)
        => new(
            owner.Id.Value,
            owner.FullName,
            owner.Phone,
            owner.Email,
            owner.Address,
            owner.Notes,
            owner.CreatedAt,
            owner.UpdatedAt);
}

public record PetSummaryDto(
    Guid Id,
    string Title,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated)
{
    public static PetSummaryDto FromDomainModel(Pet pet)
        => new(
            pet.Id.Value,
            pet.Title,
            pet.Name,
            pet.Species,
            pet.AgeYears,
            pet.IsVaccinated);
}

public record OwnerDetailsDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<PetSummaryDto> Pets)
{
    public static OwnerDetailsDto FromDomainModel(OwnerDetails details)
        => new(
            details.Owner.Id.Value,
            details.Owner.FullName,
            details.Owner.Phone,
            details.Owner.Email,
            details.Owner.Address,
            details.Owner.Notes,
            details.Owner.CreatedAt,
            details.Owner.UpdatedAt,
            details.Pets.Select(PetSummaryDto.FromDomainModel).ToList());
}

public record SearchOwnerDto(
    string? FullName = null,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null,
    DateTime? UpdatedAtFrom = null,
    DateTime? UpdatedAtTo = null);

public record CreateOwnerDto(
    string FullName,
    string Phone,
    string? Email = null,
    string? Address = null,
    string? Notes = null);

public record UpdateOwnerDto(
    string FullName,
    string Phone,
    string? Email = null,
    string? Address = null,
    string? Notes = null);

public record CreateMyOwnerDto(
    string FullName,
    string Phone,
    string? Address = null,
    string? Notes = null);

public record UpdateMyOwnerDto(
    string FullName,
    string Phone,
    string? Address = null,
    string? Notes = null);
