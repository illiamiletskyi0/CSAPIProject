using Application.Attachments.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class AttachmentErrorFactory
{
    public static ObjectResult ToObjectResult(this AttachmentException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                AttachmentNotFoundException => StatusCodes.Status404NotFound,
                AttachmentPetNotFoundException => StatusCodes.Status404NotFound,
                AttachmentInvalidFileException => StatusCodes.Status400BadRequest,
                AttachmentStorageException => StatusCodes.Status500InternalServerError,
                AttachmentUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException(
                    "Attachment error handler is not implemented.")
            }
        };
    }
}
