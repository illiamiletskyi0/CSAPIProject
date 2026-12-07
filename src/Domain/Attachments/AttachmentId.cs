namespace Domain.Attachments;

public record AttachmentId(Guid Value)
{
    public static AttachmentId Empty() => new(Guid.Empty);
    public static AttachmentId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
