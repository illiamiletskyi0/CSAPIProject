using Application.Veterinarians.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class VeterinarianErrorFactory
{
    public static ObjectResult ToObjectResult(this VeterinarianException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                VeterinarianNotFoundException => StatusCodes.Status404NotFound,
                VeterinarianEmailNotFoundException => StatusCodes.Status404NotFound,
                VeterinarianProfileNotFoundException => StatusCodes.Status404NotFound,
                VeterinarianAlreadyExistsException => StatusCodes.Status409Conflict,
                VeterinarianAlreadyLinkedException => StatusCodes.Status409Conflict,
                VeterinarianHasMedicalRecordsException => StatusCodes.Status409Conflict,
                VeterinarianEmailMissingException => StatusCodes.Status400BadRequest,
                VeterinarianUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException(
                    "Veterinarian error handler is not implemented.")
            }
        };
    }
}
