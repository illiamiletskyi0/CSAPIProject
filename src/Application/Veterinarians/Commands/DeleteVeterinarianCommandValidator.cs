using FluentValidation;

namespace Application.Veterinarians.Commands;

public class DeleteVeterinarianCommandValidator
    : AbstractValidator<DeleteVeterinarianCommand>
{
    public DeleteVeterinarianCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
