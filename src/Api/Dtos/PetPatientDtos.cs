using Domain.PetPatients;

namespace Api.Dtos;

public record PetPatientDto(
    Guid Id,
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetPatientAttributes Attributes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static PetPatientDto FromDomainModel(PetPatient petPatient)
        => new(
            petPatient.Id.Value,
            petPatient.MicrochipId,
            petPatient.Description,
            petPatient.Name,
            petPatient.Species,
            petPatient.AgeYears,
            petPatient.IsVaccinated,
            petPatient.Attributes,
            petPatient.CreatedAt,
            petPatient.UpdatedAt);
}

public record CreatePetPatientDto(
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetPatientAttributes? Attributes = null);

public record UpdatePetPatientDto(
    string MicrochipId,
    string Description,
    string Name,
    Species Species,
    int AgeYears,
    bool IsVaccinated,
    PetPatientAttributes? Attributes = null);

public record SearchPetPatientDto(
    string? MicrochipId = null,
    string? Name = null,
    Species? Species = null,
    int? AgeYearsFrom = null,
    int? AgeYearsTo = null,
    bool? IsVaccinated = null,
    DateTime? CreatedAtFrom = null,
    DateTime? CreatedAtTo = null);
