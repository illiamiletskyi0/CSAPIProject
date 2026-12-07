namespace Domain.Pets;

public record PetId(Guid Value)
{
    public static PetId Empty() => new(Guid.Empty);
    public static PetId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
