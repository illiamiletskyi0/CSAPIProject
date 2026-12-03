using Domain.Owners;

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
