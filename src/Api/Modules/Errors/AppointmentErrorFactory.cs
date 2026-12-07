using Application.Appointments.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class AppointmentErrorFactory
{
    public static ObjectResult ToObjectResult(this AppointmentException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                AppointmentNotFoundException => StatusCodes.Status404NotFound,
                AppointmentPetNotFoundException => StatusCodes.Status404NotFound,
                AppointmentVeterinarianNotFoundException => StatusCodes.Status404NotFound,
                AppointmentConflictException => StatusCodes.Status409Conflict,
                AppointmentForbiddenException => StatusCodes.Status403Forbidden,
                AppointmentNotEditableException => StatusCodes.Status409Conflict,
                AppointmentInvalidStatusTransitionException => StatusCodes.Status409Conflict,
                AppointmentUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException(
                    "Appointment error handler is not implemented.")
            }
        };
    }
}
