namespace Domain.Owners;

public record OwnerId(Guid Value)
{
    public static OwnerId Empty() => new(Guid.Empty);
    public static OwnerId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
