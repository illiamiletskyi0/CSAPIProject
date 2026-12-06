namespace Domain.Appointments;

public record AppointmentId(Guid Value)
{
    public static AppointmentId Empty() => new(Guid.Empty);
    public static AppointmentId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
