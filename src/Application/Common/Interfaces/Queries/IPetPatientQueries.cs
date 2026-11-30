using Domain.PetPatients;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IPetPatientQueries
{
    Task<IReadOnlyList<PetPatient>> GetAll(CancellationToken cancellationToken);

    Task<IReadOnlyList<PetPatient>> Filter(
        string? microchipId,
        string? name,
        Species? species,
        int? ageYearsFrom,
        int? ageYearsTo,
        bool? isVaccinated,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        CancellationToken cancellationToken);

    Task<Option<PetPatient>> GetById(PetPatientId id, CancellationToken cancellationToken);
}
