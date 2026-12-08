using FluentValidation;

namespace Application.Pets.Commands;

public class UpdatePetCommandValidator : AbstractValidator<UpdatePetCommand>
{
    public UpdatePetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.OwnerId.Value).NotEmpty();
        RuleFor(x => x.CategoryIds).NotEmpty();
        RuleForEach(x => x.CategoryIds).NotEmpty();
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(title => title.Trim().Length is >= 3 and <= 255)
            .WithMessage("Title must contain between 3 and 255 characters.");
        RuleFor(x => x.MicrochipId).NotEmpty().Length(3, 255);
        RuleFor(x => x.Description).NotEmpty().Length(3, 500);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Species).IsInEnum();
        RuleFor(x => x.AgeYears).InclusiveBetween(1, 100);
    }
}
