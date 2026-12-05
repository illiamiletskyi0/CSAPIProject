using FluentValidation;

namespace Application.Pets.Commands;

public class CreatePetCommandValidator : AbstractValidator<CreatePetCommand>
{
    public CreatePetCommandValidator()
    {
        RuleFor(x => x.OwnerId.Value).NotEmpty();
        RuleFor(x => x.CategoryIds).NotEmpty();
        RuleForEach(x => x.CategoryIds).NotEmpty();
        RuleFor(x => x.Title)
            .NotEmpty()
            .Length(3, 255)
            .When(x => x.Title is not null);
        RuleFor(x => x.MicrochipId).NotEmpty().Length(3, 255);
        RuleFor(x => x.Description).NotEmpty().Length(3, 500);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Species).IsInEnum();
        RuleFor(x => x.AgeYears).InclusiveBetween(1, 100);
        RuleFor(x => x.IsVaccinated).NotNull();
    }
}
