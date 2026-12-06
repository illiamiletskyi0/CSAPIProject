using FluentValidation;

namespace Application.Veterinarians.Commands;

public class UpdateMyVeterinarianCommandValidator
    : AbstractValidator<UpdateMyVeterinarianCommand>
{
    public UpdateMyVeterinarianCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Length(2, 255);
        RuleFor(x => x.Phone).NotEmpty().Length(5, 50);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
