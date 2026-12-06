using Api.Dtos;
using Api.Modules;
using Api.Modules.Errors;
using Application.Attachments.Commands;
using Application.Common.Interfaces.Queries;
using Domain.Attachments;
using Domain.Pets;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize(Policy = AuthPolicies.Staff)]
[ApiController]
public class PetImagesController(
    ISender sender,
    IAttachmentQueries attachmentQueries) : ControllerBase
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
        var attachments = await attachmentQueries.GetByPetId(
            new PetId(petId),
            cancellationToken);

        return attachments.Match<ActionResult<IReadOnlyList<AttachmentDto>>>(
            list => list.Select(AttachmentDto.FromDomainModel).ToList(),
            () => NotFound());
    }

    [HttpGet("/images/{id:guid}")]
    public async Task<IActionResult> DownloadImage(
        Guid id,
        CancellationToken cancellationToken)
    {
        var file = await attachmentQueries.GetFile(
            new AttachmentId(id),
            cancellationToken);

        return file.Match<IActionResult>(
            attachmentFile => File(
                attachmentFile.Content,
                attachmentFile.Attachment.ContentType,
                attachmentFile.Attachment.OriginalName),
            () => NotFound());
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
}
