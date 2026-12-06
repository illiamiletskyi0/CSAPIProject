using FluentValidation;

namespace Application.Appointments.Commands;

public class UpdateAppointmentCommandValidator
    : AbstractValidator<UpdateAppointmentCommand>
{
    public UpdateAppointmentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.PetId.Value).NotEmpty();
        RuleFor(x => x.VeterinarianId.Value).NotEmpty();
        RuleFor(x => x.ScheduledAt).NotEmpty();
        RuleFor(x => x.DurationMinutes).InclusiveBetween(15, 480);
        RuleFor(x => x.Reason).NotEmpty().Length(3, 500);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
