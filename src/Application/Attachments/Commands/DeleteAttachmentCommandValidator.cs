using FluentValidation;

namespace Application.Attachments.Commands;

public class DeleteAttachmentCommandValidator : AbstractValidator<DeleteAttachmentCommand>
{
    public DeleteAttachmentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
