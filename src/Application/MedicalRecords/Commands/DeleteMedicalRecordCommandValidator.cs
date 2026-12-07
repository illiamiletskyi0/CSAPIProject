using FluentValidation;

namespace Application.MedicalRecords.Commands;

public class DeleteMedicalRecordCommandValidator
    : AbstractValidator<DeleteMedicalRecordCommand>
{
    public DeleteMedicalRecordCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
