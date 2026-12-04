using Domain.PetCategories;

namespace Application.PetCategories.Exceptions;

public abstract class PetCategoryException(
    PetCategoryId categoryId,
    string message,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    public PetCategoryId CategoryId { get; } = categoryId;
}

public class PetCategoryAlreadyExistsException(PetCategoryId categoryId, string name)
    : PetCategoryException(categoryId, $"Pet category '{name}' already exists.");

public class PetCategoryNotFoundException(PetCategoryId categoryId)
    : PetCategoryException(categoryId, $"Pet category not found under id {categoryId}");

public class PetCategoryInUseException(PetCategoryId categoryId)
    : PetCategoryException(
        categoryId,
        $"Pet category {categoryId} cannot be deleted because it is assigned to pets.");

public class PetCategoryUnhandledException(
    PetCategoryId categoryId,
    Exception? innerException = null)
    : PetCategoryException(
        categoryId,
        $"Unhandled exception under id {categoryId}",
        innerException);
