using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.PetCategories;
using Domain.PetCategories;
using Domain.Pets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class PetCategoryRepository(ApplicationDbContext context)
    : IPetCategoryRepository, IPetCategoryQueries
{
    public async Task<IReadOnlyList<PetCategory>> GetAll(
        string? name,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        CancellationToken cancellationToken)
    {
        var query = context.PetCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var filter = name.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(filter));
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

        return await query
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

    public async Task<Option<PetCategoryDetails>> GetDetails(
        PetCategoryId id,
        CancellationToken cancellationToken)
    {
        var category = await context.PetCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (category is null)
        {
            return Option<PetCategoryDetails>.None;
        }

        var petIds = context.Set<PetCategoryLink>()
            .Where(x => x.PetCategoryId == id)
            .Select(x => x.PetId);

        var pets = await context.Pets
            .AsNoTracking()
            .Where(x => petIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return Option<PetCategoryDetails>.Some(
            new PetCategoryDetails(category, pets));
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
