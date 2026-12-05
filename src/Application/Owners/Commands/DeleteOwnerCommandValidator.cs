using FluentValidation;

namespace Application.Owners.Commands;

public class DeleteOwnerCommandValidator : AbstractValidator<DeleteOwnerCommand>
{
    public DeleteOwnerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
