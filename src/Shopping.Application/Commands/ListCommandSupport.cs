using Shopping.Application.Ports;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

internal static class ListCommandSupport
{
    /// <summary>Loads a list the command targets, or fails if it does not exist.</summary>
    public static async Task<ShoppingList> LoadAsync(
        IShoppingListRepository lists,
        ShoppingListId listId,
        CancellationToken cancellationToken) =>
        await lists.GetAsync(listId, cancellationToken) ?? throw new ListNotFoundException(listId);
}
