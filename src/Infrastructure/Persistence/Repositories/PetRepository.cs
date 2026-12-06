using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Owners;
using Domain.Pets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PetRepository(ApplicationDbContext context) : IPetRepository, IPetQueries
{
    public async Task<IReadOnlyList<Pet>> GetAll(CancellationToken cancellationToken)
    {
        return await context.Pets
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Pet>> Filter(
        string? microchipId,
        string? name,
        Species? species,
        int? ageYearsFrom,
        int? ageYearsTo,
        bool? isVaccinated,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        OwnerId? ownerId,
        CancellationToken cancellationToken)
    {
        IQueryable<Pet> query = context.Pets
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory);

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

        if (ownerId is not null)
        {
            query = query.Where(x => x.OwnerId == ownerId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Pet>> GetByOwnerId(
        OwnerId ownerId,
        CancellationToken cancellationToken)
    {
        return await context.Pets
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .Where(x => x.OwnerId == ownerId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Pet>> GetById(PetId id, CancellationToken cancellationToken)
    {
        var entity = await context.Pets
            .Include(x => x.Owner)
            .Include(x => x.CategoryLinks)
            .ThenInclude(x => x.PetCategory)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity ?? Option<Pet>.None;
    }

    public async Task<Option<Pet>> GetByTitle(string title, CancellationToken cancellationToken)
    {
        var entity = await context.Pets.FirstOrDefaultAsync(x => x.Title == title, cancellationToken);
        return entity ?? Option<Pet>.None;
    }

    public async Task<Option<Pet>> GetByMicrochipId(string microchipId, CancellationToken cancellationToken)
    {
        var entity = await context.Pets.FirstOrDefaultAsync(x => x.MicrochipId == microchipId, cancellationToken);
        return entity ?? Option<Pet>.None;
    }

    public async Task<Pet> Add(Pet pet, CancellationToken cancellationToken)
    {
        context.Pets.Add(pet);
        await context.SaveChangesAsync(cancellationToken);
        await LoadOwnerAsync(pet, cancellationToken);
        return pet;
    }

    public async Task<Pet> Update(Pet pet, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            await LoadOwnerAsync(pet, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return pet;
    }

    private async Task LoadOwnerAsync(Pet pet, CancellationToken cancellationToken)
    {
        if (pet.Owner is not null && pet.Owner.Id == pet.OwnerId)
        {
            return;
        }

        var owner = await context.Owners
            .FirstOrDefaultAsync(x => x.Id == pet.OwnerId, cancellationToken);

        if (owner is not null)
        {
            context.Entry(pet).Reference(x => x.Owner).CurrentValue = owner;
        }
    }

    public async Task Delete(Pet pet, CancellationToken cancellationToken)
    {
        context.Pets.Remove(pet);
        await context.SaveChangesAsync(cancellationToken);
    }
}
