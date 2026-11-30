using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.PetPatients;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PetPatientRepository(ApplicationDbContext context) : IPetPatientRepository, IPetPatientQueries
{
    public async Task<IReadOnlyList<PetPatient>> GetAll(CancellationToken cancellationToken)
    {
        return await context.PetPatients.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PetPatient>> Filter(
        string? microchipId,
        string? name,
        Species? species,
        int? ageYearsFrom,
        int? ageYearsTo,
        bool? isVaccinated,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        CancellationToken cancellationToken)
    {
        var query = context.PetPatients.AsNoTracking();

        if (!string.IsNullOrEmpty(microchipId))
        {
            var microchipIdFilter = microchipId.Trim().ToLower();
            query = query.Where(x => x.MicrochipId.ToLower().Contains(microchipIdFilter));
        }

        if (!string.IsNullOrEmpty(name))
        {
            var nameFilter = name.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(nameFilter));
        }

        if (species is not null)
        {
            query = query.Where(x => x.Species == species);
        }

        if (ageYearsFrom is not null)
        {
            query = query.Where(x => x.AgeYears >= ageYearsFrom);
        }

        if (ageYearsTo is not null)
        {
            query = query.Where(x => x.AgeYears <= ageYearsTo);
        }

        if (isVaccinated is not null)
        {
            query = query.Where(x => x.IsVaccinated == isVaccinated);
        }

        if (createdAtFrom is not null)
        {
            var from = DateTime.SpecifyKind(createdAtFrom.Value, DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (createdAtTo is not null)
        {
            var to = DateTime.SpecifyKind(createdAtTo.Value, DateTimeKind.Utc);
            query = query.Where(x => x.CreatedAt <= to);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<Option<PetPatient>> GetById(PetPatientId id, CancellationToken cancellationToken)
    {
        var entity = await context.PetPatients.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity ?? Option<PetPatient>.None;
    }

    public async Task<Option<PetPatient>> GetByMicrochipId(string microchipId, CancellationToken cancellationToken)
    {
        var entity = await context.PetPatients.FirstOrDefaultAsync(x => x.MicrochipId == microchipId, cancellationToken);
        return entity ?? Option<PetPatient>.None;
    }

    public async Task<PetPatient> Add(PetPatient petPatient, CancellationToken cancellationToken)
    {
        context.PetPatients.Add(petPatient);
        await context.SaveChangesAsync(cancellationToken);
        return petPatient;
    }

    public async Task<PetPatient> Update(PetPatient petPatient, CancellationToken cancellationToken)
    {
        context.PetPatients.Update(petPatient);
        await context.SaveChangesAsync(cancellationToken);
        return petPatient;
    }

    public async Task Delete(PetPatient petPatient, CancellationToken cancellationToken)
    {
        context.PetPatients.Remove(petPatient);
        await context.SaveChangesAsync(cancellationToken);
    }
}
