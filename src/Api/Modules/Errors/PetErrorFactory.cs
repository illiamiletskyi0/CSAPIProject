using Application.Pets.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class PetErrorFactory
{
    public static ObjectResult ToObjectResult(this PetException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                PetAlreadyExistsException => StatusCodes.Status409Conflict,
                PetNotFoundException => StatusCodes.Status404NotFound,
                PetOwnerNotFoundException => StatusCodes.Status404NotFound,
                PetUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException("Pet error handler is not implemented.")
            }
        };
    }
}
