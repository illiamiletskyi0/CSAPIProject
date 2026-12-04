using FluentValidation;

namespace Application.PetCategories.Commands;

public class UpdatePetCategoryCommandValidator : AbstractValidator<UpdatePetCategoryCommand>
{
    public UpdatePetCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
    }
}
