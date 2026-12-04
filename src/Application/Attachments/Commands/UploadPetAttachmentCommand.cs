using Application.Attachments.Exceptions;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Storage;
using Domain.Attachments;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Attachments.Commands;

public record UploadPetAttachmentCommand : IRequest<Either<AttachmentException, Attachment>>
{
    public required PetId PetId { get; init; }
    public required string OriginalName { get; init; }
    public required string ContentType { get; init; }
    public required long SizeBytes { get; init; }
    public required Stream FileStream { get; init; }
}

public class UploadPetAttachmentCommandHandler(
    IPetRepository petRepository,
    IAttachmentRepository attachmentRepository,
    IFileStorage fileStorage,
    IOptions<AttachmentOptions> options)
    : IRequestHandler<UploadPetAttachmentCommand, Either<AttachmentException, Attachment>>
{
    private static readonly IReadOnlyDictionary<string, string> ContentTypeByExtension =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

    public async Task<Either<AttachmentException, Attachment>> Handle(
        UploadPetAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var pet = await petRepository.GetById(request.PetId, cancellationToken);

        return await pet.MatchAsync(
            _ => UploadAsync(request, cancellationToken),
            () => new AttachmentPetNotFoundException(request.PetId));
    }

    private async Task<Either<AttachmentException, Attachment>> UploadAsync(
        UploadPetAttachmentCommand request,
        CancellationToken cancellationToken)
    {
        var originalName = Path.GetFileName(request.OriginalName);
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        var contentType = request.ContentType.Trim();

        var validationError = ValidateFile(
            originalName,
            extension,
            contentType,
            request.SizeBytes,
            request.FileStream);

        if (validationError is not null)
        {
            return validationError;
        }

        var attachmentId = AttachmentId.New();
        var storagePath = $"{request.PetId.Value}/{attachmentId.Value}{extension}";

        try
        {
            await fileStorage.SaveAsync(
                storagePath,
                request.FileStream,
                contentType,
                cancellationToken);
        }
        catch (Exception exception)
        {
            return new AttachmentStorageException(
                $"Failed to store attachment {attachmentId}.",
                exception);
        }

        Attachment attachment;

        try
        {
            attachment = Attachment.New(
                attachmentId,
                request.PetId,
                originalName,
                storagePath,
                contentType,
                request.SizeBytes);
        }
        catch (Exception exception)
        {
            await DeleteFileSafeAsync(storagePath, cancellationToken);
            return new AttachmentInvalidFileException(exception.Message);
        }

        try
        {
            return await attachmentRepository.Add(attachment, cancellationToken);
        }
        catch (Exception exception)
        {
            await DeleteFileSafeAsync(storagePath, cancellationToken);
            return new AttachmentUnhandledException(attachment.Id, exception);
        }
    }

    private AttachmentInvalidFileException? ValidateFile(
        string originalName,
        string extension,
        string contentType,
        long sizeBytes,
        Stream fileStream)
    {
        if (string.IsNullOrWhiteSpace(originalName))
        {
            return new AttachmentInvalidFileException("Original file name is required.");
        }

        if (fileStream is null || !fileStream.CanRead)
        {
            return new AttachmentInvalidFileException("File content is required.");
        }

        if (sizeBytes <= 0)
        {
            return new AttachmentInvalidFileException("File is empty.");
        }

        if (sizeBytes > options.Value.MaxSizeBytes)
        {
            return new AttachmentInvalidFileException(
                $"File size must not exceed {options.Value.MaxSizeBytes} bytes.");
        }

        if (!options.Value.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            return new AttachmentInvalidFileException(
                $"Content type '{contentType}' is not allowed.");
        }

        if (!options.Value.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return new AttachmentInvalidFileException(
                $"File extension '{extension}' is not allowed.");
        }

        if (!ContentTypeByExtension.TryGetValue(extension, out var expectedContentType) ||
            !string.Equals(expectedContentType, contentType, StringComparison.OrdinalIgnoreCase))
        {
            return new AttachmentInvalidFileException(
                $"File extension '{extension}' does not match content type '{contentType}'.");
        }

        return null;
    }

    private async Task DeleteFileSafeAsync(string storagePath, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorage.DeleteAsync(storagePath, cancellationToken);
        }
        catch
        {
            // Best-effort cleanup: a failed delete must not hide the original error.
        }
    }
}
