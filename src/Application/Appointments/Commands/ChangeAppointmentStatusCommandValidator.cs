using FluentValidation;

namespace Application.Appointments.Commands;

public class ChangeAppointmentStatusCommandValidator
    : AbstractValidator<ChangeAppointmentStatusCommand>
{
    public ChangeAppointmentStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}
