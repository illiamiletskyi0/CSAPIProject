using FluentValidation;

namespace Application.PetCategories.Commands;

public class CreatePetCategoryCommandValidator : AbstractValidator<CreatePetCategoryCommand>
{
    public CreatePetCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
    }
}
