using Application.MedicalRecords.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class MedicalRecordErrorFactory
{
    public static ObjectResult ToObjectResult(this MedicalRecordException error)
    {
        if (error is MedicalRecordVeterinarianRequiredException)
        {
            return new BadRequestObjectResult(
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>
                    {
                        ["veterinarianId"] = ["Veterinarian id is required."]
                    })
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "One or more validation errors occurred."
                });
        }

        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                MedicalRecordNotFoundException => StatusCodes.Status404NotFound,
                MedicalRecordPetNotFoundException => StatusCodes.Status404NotFound,
                MedicalRecordVeterinarianNotFoundException => StatusCodes.Status404NotFound,
                MedicalRecordAppointmentNotFoundException => StatusCodes.Status404NotFound,
                MedicalRecordAppointmentPetMismatchException => StatusCodes.Status409Conflict,
                MedicalRecordForbiddenException => StatusCodes.Status403Forbidden,
                MedicalRecordUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException(
                    "Medical record error handler is not implemented.")
            }
        };
    }
}
