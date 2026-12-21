using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

public sealed record CloseShoppingListCommand(ShoppingListId ListId, UserId By, string? Store);

/// <summary>
/// Closes the list and opens the owner's next list with the pending items and the sharing carried over.
/// Both streams are staged and committed together, so the owner always has exactly one open list.
/// </summary>
public sealed class CloseShoppingListHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(CloseShoppingListCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var current = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        var store = string.IsNullOrWhiteSpace(command.Store) ? (Store?)null : new Store(command.Store);
        current.Close(store, command.By, at);

        var carriedOver = current.PendingItems
            .Select(item => new CarriedOverItem(ItemId.New(), item.Name, item.Quantity, item.AddedBy, current.Id))
            .ToList();

        var next = ShoppingList.Open(current.OwnerId, current.Number + 1, carriedOver, current.SharedWith, at, current.Name);

        await lists.SaveAsync(current, cancellationToken);
        await lists.SaveAsync(next, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
