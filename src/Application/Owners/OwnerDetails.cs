using Domain.Owners;
using Domain.Pets;

namespace Application.Owners;

public record OwnerDetails(Owner Owner, IReadOnlyList<Pet> Pets);
