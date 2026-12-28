namespace Sprout.Application.Features.ListTypes.SetHasQuantities;

public sealed record SetHasQuantitiesCommand(Guid ListTypeId, bool HasQuantities) : ICommand;
