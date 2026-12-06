using Application.Owners.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class OwnerErrorFactory
{
    public static ObjectResult ToObjectResult(this OwnerException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                OwnerNotFoundException => StatusCodes.Status404NotFound,
                OwnerEmailNotFoundException => StatusCodes.Status404NotFound,
                OwnerProfileNotFoundException => StatusCodes.Status404NotFound,
                OwnerAlreadyExistsException => StatusCodes.Status409Conflict,
                OwnerAlreadyLinkedException => StatusCodes.Status409Conflict,
                OwnerHasPetsException => StatusCodes.Status409Conflict,
                OwnerEmailMissingException => StatusCodes.Status400BadRequest,
                OwnerUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException("Owner error handler is not implemented.")
            }
        };
    }
}
