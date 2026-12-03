using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Ports;

/// <summary>
/// Persistence port for <see cref="ShoppingList"/>. Implemented by infrastructure (Marten, later).
/// </summary>
public interface IShoppingListRepository
{
    /// <summary>
    /// Returns the household's open list, or null if it has none yet.
    /// Implementations find it through the current-list projection.
    /// </summary>
    Task<ShoppingList?> FindOpenListAsync(HouseholdId householdId, CancellationToken cancellationToken);

    /// <summary>
    /// Stages the list's uncommitted events. Works for both a new list (its ShoppingListOpened
    /// event is uncommitted) and an existing one. Nothing is durable until
    /// <see cref="IUnitOfWork.CommitAsync"/> is called.
    /// </summary>
    Task SaveAsync(ShoppingList list, CancellationToken cancellationToken);
}
