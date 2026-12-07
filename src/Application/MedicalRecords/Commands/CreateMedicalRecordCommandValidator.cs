using FluentValidation;

namespace Application.MedicalRecords.Commands;

public class CreateMedicalRecordCommandValidator
    : AbstractValidator<CreateMedicalRecordCommand>
{
    public CreateMedicalRecordCommandValidator()
    {
        RuleFor(x => x.PetId.Value).NotEmpty();
        RuleFor(x => x.VeterinarianId)
            .NotEqual(Guid.Empty)
            .When(x => x.VeterinarianId is not null);
        RuleFor(x => x.AppointmentId)
            .Must(id => id is null || id.Value != Guid.Empty)
            .WithMessage("Appointment id cannot be empty.");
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
