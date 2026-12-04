using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.Owners;
using Domain.Owners;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class OwnerRepository(ApplicationDbContext context) : IOwnerRepository, IOwnerQueries
{
    public async Task<IReadOnlyList<Owner>> GetAll(string? search, CancellationToken cancellationToken)
    {
        var query = context.Owners.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var filter = search.Trim().ToLower();

            query = query.Where(x =>
                x.FullName.ToLower().Contains(filter) ||
                x.Phone.ToLower().Contains(filter) ||
                (x.Email != null && x.Email.ToLower().Contains(filter)));
        }

        return await query
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Owner>> GetById(OwnerId id, CancellationToken cancellationToken)
    {
        var entity = await context.Owners
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Owner>.None;
    }

    public async Task<Option<OwnerDetails>> GetDetails(
        OwnerId id,
        CancellationToken cancellationToken)
    {
        var owner = await context.Owners
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (owner is null)
        {
            return Option<OwnerDetails>.None;
        }

        var pets = await context.Pets
            .AsNoTracking()
            .Where(x => x.OwnerId == id)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return Option<OwnerDetails>.Some(new OwnerDetails(owner, pets));
    }

    public async Task<Owner> Add(Owner owner, CancellationToken cancellationToken)
    {
        context.Owners.Add(owner);
        await context.SaveChangesAsync(cancellationToken);
        return owner;
    }

    public async Task<Owner> Update(Owner owner, CancellationToken cancellationToken)
    {
        context.Owners.Update(owner);
        await context.SaveChangesAsync(cancellationToken);
        return owner;
    }

    public async Task Delete(Owner owner, CancellationToken cancellationToken)
    {
        context.Owners.Remove(owner);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasPets(OwnerId id, CancellationToken cancellationToken)
    {
        return context.Pets.AnyAsync(x => x.OwnerId == id, cancellationToken);
    }
}
