namespace Application.Attachments;

public class AttachmentOptions
{
    public long MaxSizeBytes { get; set; } = 10485760;
    public string[] AllowedContentTypes { get; set; } = { "image/jpeg", "image/png", "image/webp" };
    public string[] AllowedExtensions { get; set; } = { ".jpg", ".jpeg", ".png", ".webp" };
}
