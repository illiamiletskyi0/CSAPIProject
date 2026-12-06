using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Veterinarians;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class VeterinarianRepository(ApplicationDbContext context)
    : IVeterinarianRepository, IVeterinarianQueries
{
    public async Task<IReadOnlyList<Veterinarian>> GetAll(
        string? fullName,
        string? phone,
        string? email,
        string? address,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        DateTime? updatedAtFrom,
        DateTime? updatedAtTo,
        CancellationToken cancellationToken)
    {
        var query = context.Veterinarians.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var filter = fullName.Trim().ToLower();
            query = query.Where(x => x.FullName.ToLower().Contains(filter));
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            var filter = phone.Trim().ToLower();
            query = query.Where(x => x.Phone.ToLower().Contains(filter));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var filter = email.Trim().ToLower();
            query = query.Where(x =>
                x.Email != null && x.Email.ToLower().Contains(filter));
        }

        if (!string.IsNullOrWhiteSpace(address))
        {
            var filter = address.Trim().ToLower();
            query = query.Where(x =>
                x.Address != null && x.Address.ToLower().Contains(filter));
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

        if (updatedAtFrom is not null)
        {
            var from = DateTime.SpecifyKind(updatedAtFrom.Value, DateTimeKind.Utc);
            query = query.Where(x => x.UpdatedAt != null && x.UpdatedAt >= from);
        }

        if (updatedAtTo is not null)
        {
            var to = DateTime.SpecifyKind(updatedAtTo.Value, DateTimeKind.Utc);
            query = query.Where(x => x.UpdatedAt != null && x.UpdatedAt <= to);
        }

        return await query
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Veterinarian>> GetById(
        VeterinarianId id,
        CancellationToken cancellationToken)
    {
        var entity = await context.Veterinarians
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Veterinarian>.None;
    }

    public async Task<Option<Veterinarian>> GetByEmail(
        string email,
        CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var entity = await context.Veterinarians
            .FirstOrDefaultAsync(
                x => x.Email != null && x.Email.ToLower() == normalized,
                cancellationToken);

        return entity ?? Option<Veterinarian>.None;
    }

    public async Task<Option<Veterinarian>> GetByExternalUserId(
        string externalUserId,
        CancellationToken cancellationToken)
    {
        var entity = await context.Veterinarians
            .FirstOrDefaultAsync(
                x => x.ExternalUserId == externalUserId,
                cancellationToken);

        return entity ?? Option<Veterinarian>.None;
    }

    public async Task<Veterinarian> Add(
        Veterinarian veterinarian,
        CancellationToken cancellationToken)
    {
        context.Veterinarians.Add(veterinarian);
        await context.SaveChangesAsync(cancellationToken);
        return veterinarian;
    }

    public async Task<Veterinarian> Update(
        Veterinarian veterinarian,
        CancellationToken cancellationToken)
    {
        context.Veterinarians.Update(veterinarian);
        await context.SaveChangesAsync(cancellationToken);
        return veterinarian;
    }

    public async Task Delete(
        Veterinarian veterinarian,
        CancellationToken cancellationToken)
    {
        context.Veterinarians.Remove(veterinarian);
        await context.SaveChangesAsync(cancellationToken);
    }
}
