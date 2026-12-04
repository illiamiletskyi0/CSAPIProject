using FluentValidation;

namespace Application.PetCategories.Commands;

public class DeletePetCategoryCommandValidator : AbstractValidator<DeletePetCategoryCommand>
{
    public DeletePetCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
