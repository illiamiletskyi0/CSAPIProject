using Domain.Attachments;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IAttachmentRepository
{
    Task<Attachment> Add(Attachment attachment, CancellationToken cancellationToken);
    Task<Option<Attachment>> GetById(AttachmentId id, CancellationToken cancellationToken);
    Task Delete(Attachment attachment, CancellationToken cancellationToken);
}
