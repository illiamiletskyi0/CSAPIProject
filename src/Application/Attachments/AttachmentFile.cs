using Domain.Attachments;

namespace Application.Attachments;

public record AttachmentFile(Attachment Attachment, Stream Content);
