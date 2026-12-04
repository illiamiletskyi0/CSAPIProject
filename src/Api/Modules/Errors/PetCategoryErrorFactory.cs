using Application.PetCategories.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class PetCategoryErrorFactory
{
    public static ObjectResult ToObjectResult(this PetCategoryException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                PetCategoryAlreadyExistsException => StatusCodes.Status409Conflict,
                PetCategoryInUseException => StatusCodes.Status409Conflict,
                PetCategoryNotFoundException => StatusCodes.Status404NotFound,
                PetCategoryUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException(
                    "Pet category error handler is not implemented.")
            }
        };
    }
}
