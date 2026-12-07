using Domain.Veterinarians;

namespace Api.Dtos;

public record VeterinarianDto(
    Guid Id,
    string FullName,
    string Phone,
    string? Email,
    string? Address,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static VeterinarianDto FromDomainModel(Veterinarian veterinarian)
        => new(
            veterinarian.Id.Value,
            veterinarian.FullName,
            veterinarian.Phone,
            veterinarian.Email,
            veterinarian.Address,
            veterinarian.Notes,
            veterinarian.CreatedAt,
            veterinarian.UpdatedAt);
}

public record SearchVeterinarianDto(
    string? FullName = null,
    string? Phone = null,
    string? Email = null,
    string? Address = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null,
    DateTime? UpdatedAtFrom = null,
    DateTime? UpdatedAtTo = null);

public record CreateVeterinarianDto(
    string FullName,
    string Phone,
    string? Email = null,
    string? Address = null,
    string? Notes = null);

public record UpdateVeterinarianDto(
    string FullName,
    string Phone,
    string? Email = null,
    string? Address = null,
    string? Notes = null);

public record CreateMyVeterinarianDto(
    string FullName,
    string Phone,
    string? Address = null,
    string? Notes = null);

public record UpdateMyVeterinarianDto(
    string FullName,
    string Phone,
    string? Address = null,
    string? Notes = null);
