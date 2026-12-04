using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.PetCategories;
using Domain.Pets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PetCategoryRepository(ApplicationDbContext context)
    : IPetCategoryRepository, IPetCategoryQueries
{
    public async Task<IReadOnlyList<PetCategory>> GetAll(CancellationToken cancellationToken)
    {
        return await context.PetCategories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<PetCategory>> GetById(
        PetCategoryId id,
        CancellationToken cancellationToken)
    {
        var entity = await context.PetCategories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<PetCategory>.None;
    }

    public async Task<Option<PetCategory>> GetByName(
        string name,
        CancellationToken cancellationToken)
    {
        var entity = await context.PetCategories
            .FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

        return entity ?? Option<PetCategory>.None;
    }

    public async Task<IReadOnlyList<PetCategory>> GetByIds(
        IReadOnlyCollection<PetCategoryId> ids,
        CancellationToken cancellationToken)
    {
        return await context.PetCategories
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<PetCategory> Add(
        PetCategory category,
        CancellationToken cancellationToken)
    {
        context.PetCategories.Add(category);
        await context.SaveChangesAsync(cancellationToken);
        return category;
    }

    public async Task<PetCategory> Update(
        PetCategory category,
        CancellationToken cancellationToken)
    {
        context.PetCategories.Update(category);
        await context.SaveChangesAsync(cancellationToken);
        return category;
    }

    public async Task Delete(PetCategory category, CancellationToken cancellationToken)
    {
        context.PetCategories.Remove(category);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsInUse(PetCategoryId id, CancellationToken cancellationToken)
    {
        return context.Set<PetCategoryLink>()
            .AnyAsync(x => x.PetCategoryId == id, cancellationToken);
    }
}
