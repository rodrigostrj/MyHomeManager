using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application;

/// <summary>
/// Commands target the household, not a list. This resolves its open list.
/// A household with no list yet gets list number 1. The new list is returned unsaved,
/// so it is persisted only if the command succeeds.
/// </summary>
internal static class OpenListResolver
{
    public static async Task<ShoppingList> GetOrOpenAsync(
        IShoppingListRepository lists,
        HouseholdId householdId,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        var open = await lists.FindOpenListAsync(householdId, cancellationToken);

        return open ?? ShoppingList.Open(householdId, 1, [], at);
    }
}
