using Application.Attachments;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Domain.Attachments;
using Domain.Pets;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class AttachmentRepository(
    ApplicationDbContext context,
    IFileStorage fileStorage)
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

    public async Task<Option<AttachmentFile>> GetFile(
        AttachmentId id,
        CancellationToken cancellationToken)
    {
        var attachment = await GetById(id, cancellationToken);

        return await attachment.MatchAsync(
            async existing =>
            {
                var content = await fileStorage.OpenReadAsync(
                    existing.StoragePath,
                    cancellationToken);

                return content.Match(
                    stream => Option<AttachmentFile>.Some(
                        new AttachmentFile(existing, stream)),
                    () => Option<AttachmentFile>.None);
            },
            () => Task.FromResult(Option<AttachmentFile>.None));
    }

    public async Task<Option<IReadOnlyList<Attachment>>> GetByPetId(
        PetId petId,
        CancellationToken cancellationToken)
    {
        var petExists = await context.Pets
            .AsNoTracking()
            .AnyAsync(x => x.Id == petId, cancellationToken);

        if (!petExists)
        {
            return Option<IReadOnlyList<Attachment>>.None;
        }

        var attachments = await context.Attachments
            .AsNoTracking()
            .Where(x => x.PetId == petId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return Option<IReadOnlyList<Attachment>>.Some(attachments);
    }

    public async Task Delete(
        Attachment attachment,
        CancellationToken cancellationToken)
    {
        context.Attachments.Remove(attachment);
        await context.SaveChangesAsync(cancellationToken);
    }
}
