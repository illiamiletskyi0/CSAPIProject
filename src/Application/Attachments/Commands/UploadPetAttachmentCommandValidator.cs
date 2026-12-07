using FluentValidation;

namespace Application.Attachments.Commands;

public class UploadPetAttachmentCommandValidator : AbstractValidator<UploadPetAttachmentCommand>
{
    public UploadPetAttachmentCommandValidator()
    {
        RuleFor(x => x.PetId.Value).NotEmpty();
        RuleFor(x => x.OriginalName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SizeBytes).GreaterThan(0);
        RuleFor(x => x.FileStream).NotNull();
    }
}
