using Domain.Owners;

namespace Tests.Data.Owners;

public static class OwnersTestData
{
    public static readonly OwnerId FirstTestOwnerId =
        new(Guid.Parse("10000000-0000-0000-0000-000000000001"));

    public static readonly OwnerId SecondTestOwnerId =
        new(Guid.Parse("10000000-0000-0000-0000-000000000002"));

    public static Owner FirstTestOwner() => Owner.New(
        FirstTestOwnerId,
        "John Doe",
        "+380501112233",
        "john.doe@example.com",
        "Kyiv, Main Street 1");

    public static Owner SecondTestOwner() => Owner.New(
        SecondTestOwnerId,
        "Jane Smith",
        "+380671112233",
        "jane.smith@example.com",
        "Lviv, Green Street 2");
}
