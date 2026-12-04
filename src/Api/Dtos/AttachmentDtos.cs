using System.ComponentModel.DataAnnotations;
using Domain.Attachments;
using Microsoft.AspNetCore.Http;

namespace Api.Dtos;

public class UploadPetImageRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;
}

public record AttachmentDto(
    Guid Id,
    Guid PetId,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    DateTime CreatedAt)
{
    public static AttachmentDto FromDomainModel(Attachment attachment)
        => new(
            attachment.Id.Value,
            attachment.PetId.Value,
            attachment.OriginalName,
            attachment.ContentType,
            attachment.SizeBytes,
            attachment.CreatedAt);
}
