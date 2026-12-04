using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Attachments;
using Domain.Pets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class AttachmentRepository(ApplicationDbContext context)
    : IAttachmentRepository, IAttachmentQueries
{
    public async Task<Attachment> Add(
        Attachment attachment,
        CancellationToken cancellationToken)
    {
        context.Attachments.Add(attachment);
        await context.SaveChangesAsync(cancellationToken);
        return attachment;
    }

    public async Task<Option<Attachment>> GetById(
        AttachmentId id,
        CancellationToken cancellationToken)
    {
        var entity = await context.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Attachment>.None;
    }

    public async Task<IReadOnlyList<Attachment>> GetByPetId(
        PetId petId,
        CancellationToken cancellationToken)
    {
        return await context.Attachments
            .AsNoTracking()
            .Where(x => x.PetId == petId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task Delete(
        Attachment attachment,
        CancellationToken cancellationToken)
    {
        context.Attachments.Remove(attachment);
        await context.SaveChangesAsync(cancellationToken);
    }
}
