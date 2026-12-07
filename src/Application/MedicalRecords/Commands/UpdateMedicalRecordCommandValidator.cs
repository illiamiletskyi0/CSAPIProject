using FluentValidation;

namespace Application.MedicalRecords.Commands;

public class UpdateMedicalRecordCommandValidator
    : AbstractValidator<UpdateMedicalRecordCommand>
{
    public UpdateMedicalRecordCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Title).NotEmpty().Length(3, 255);
        RuleFor(x => x.Description).NotEmpty().Length(3, 2000);
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.NextDueAt)
            .Must((command, nextDueAt) =>
                nextDueAt is null || nextDueAt > command.RecordedAt)
            .WithMessage("Next due time must be after the recorded time.");
    }
}
