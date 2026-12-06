namespace Domain.Veterinarians;

public record VeterinarianId(Guid Value)
{
    public static VeterinarianId Empty() => new(Guid.Empty);
    public static VeterinarianId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
