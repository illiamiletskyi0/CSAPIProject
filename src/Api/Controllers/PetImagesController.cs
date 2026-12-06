using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Attachments.Commands;
using Application.Attachments.Exceptions;
using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Queries;
using Domain.Attachments;
using Domain.Pets;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
public class PetImagesController(
    ISender sender,
    IAttachmentQueries attachmentQueries,
    IPetQueries petQueries,
    IOwnerQueries ownerQueries,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("/pets/{petId:guid}/images")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<AttachmentDto>> UploadImage(
        Guid petId,
        [FromForm] UploadPetImageRequest request,
        CancellationToken cancellationToken)
    {
        var file = request.File;
        await using var stream = file.OpenReadStream();

        var command = new UploadPetAttachmentCommand
        {
            PetId = new PetId(petId),
            OriginalName = file.FileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            FileStream = stream
        };

        var result = await sender.Send(command, cancellationToken);

        return result.Match<ActionResult<AttachmentDto>>(
            attachment => CreatedAtAction(
                nameof(DownloadImage),
                new { id = attachment.Id.Value },
                AttachmentDto.FromDomainModel(attachment)),
            error => error.ToObjectResult());
    }

    [HttpGet("/pets/{petId:guid}/images")]
    public async Task<ActionResult<IReadOnlyList<AttachmentDto>>> GetImages(
        Guid petId,
        CancellationToken cancellationToken)
    {
        if (!await CanAccessPetAsync(new PetId(petId), cancellationToken))
        {
            return new AttachmentPetNotFoundException(
                new PetId(petId)).ToObjectResult();
        }

        var attachments = await attachmentQueries.GetByPetId(
            new PetId(petId),
            cancellationToken);

        return attachments.Match<ActionResult<IReadOnlyList<AttachmentDto>>>(
            list => list.Select(AttachmentDto.FromDomainModel).ToList(),
            () => new AttachmentPetNotFoundException(
                new PetId(petId)).ToObjectResult());
    }

    [HttpGet("/images/{id:guid}")]
    public async Task<IActionResult> DownloadImage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var file = await attachmentQueries.GetFile(
            new AttachmentId(id),
            cancellationToken);

        if (file.IsNone)
        {
            return new AttachmentNotFoundException(
                new AttachmentId(id)).ToObjectResult();
        }

        var attachmentFile = file.Match(x => x, () => null!);

        if (!await CanAccessPetAsync(
                attachmentFile.Attachment.PetId,
                cancellationToken))
        {
            return new AttachmentPetNotFoundException(
                attachmentFile.Attachment.PetId).ToObjectResult();
        }

        return File(
            attachmentFile.Content,
            attachmentFile.Attachment.ContentType,
            attachmentFile.Attachment.OriginalName);
    }

    [HttpDelete("/images/{id:guid}")]
    public async Task<IActionResult> DeleteImage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new DeleteAttachmentCommand { Id = id },
            cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            error => error.ToObjectResult());
    }

    private async Task<bool> CanAccessPetAsync(
        PetId petId,
        CancellationToken cancellationToken)
    {
        if (currentUser.IsStaff)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return false;
        }

        var pet = await petQueries.GetById(petId, cancellationToken);

        if (pet.IsNone)
        {
            return false;
        }

        var owner = await ownerQueries.GetByExternalUserId(
            currentUser.UserId,
            cancellationToken);

        return owner.Match(
            o => o.Id == pet.Match(x => x, () => null!).OwnerId,
            () => false);
    }
}
