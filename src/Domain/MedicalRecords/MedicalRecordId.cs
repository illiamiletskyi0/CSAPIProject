namespace Domain.MedicalRecords;

public record MedicalRecordId(Guid Value)
{
    public static MedicalRecordId Empty() => new(Guid.Empty);

    public static MedicalRecordId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
