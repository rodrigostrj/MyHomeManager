using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

public sealed record CloseShoppingListCommand(HouseholdId HouseholdId, string? Store, MemberId ClosedBy);

/// <summary>
/// Closes the open list and opens the next one with the pending items carried over.
/// Both streams are staged and committed together, so the household always has exactly one open list.
/// </summary>
public sealed class CloseShoppingListHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(CloseShoppingListCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var current = await OpenListResolver.GetOrOpenAsync(lists, command.HouseholdId, at, cancellationToken);

        // Throws if nothing has been bought, so no next list is created in that case.
        var store = string.IsNullOrWhiteSpace(command.Store) ? (Store?)null : new Store(command.Store);
        current.Close(store, command.ClosedBy, at);

        var carriedOver = current.PendingItems
            .Select(item => new CarriedOverItem(ItemId.New(), item.Name, item.Quantity, item.AddedBy, current.Id))
            .ToList();

        var next = ShoppingList.Open(command.HouseholdId, current.Number + 1, carriedOver, at);

        await lists.SaveAsync(current, cancellationToken);
        await lists.SaveAsync(next, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
