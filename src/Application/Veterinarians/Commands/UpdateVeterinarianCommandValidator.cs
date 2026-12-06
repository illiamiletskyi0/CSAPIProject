using FluentValidation;

namespace Application.Veterinarians.Commands;

public class UpdateVeterinarianCommandValidator
    : AbstractValidator<UpdateVeterinarianCommand>
{
    public UpdateVeterinarianCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().Length(2, 255);
        RuleFor(x => x.Phone).NotEmpty().Length(5, 50);
        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
