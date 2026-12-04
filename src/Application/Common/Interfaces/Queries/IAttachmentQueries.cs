using Application.Attachments;
using Domain.Attachments;
using Domain.Pets;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IAttachmentQueries
{
    Task<Option<Attachment>> GetById(AttachmentId id, CancellationToken cancellationToken);
    Task<Option<AttachmentFile>> GetFile(AttachmentId id, CancellationToken cancellationToken);
    Task<Option<IReadOnlyList<Attachment>>> GetByPetId(
        PetId petId,
        CancellationToken cancellationToken);
}
