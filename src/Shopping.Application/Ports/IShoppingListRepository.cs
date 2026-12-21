using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Ports;

/// <summary>
/// Persistence port for <see cref="ShoppingList"/>. Implemented by infrastructure (Marten, later).
/// </summary>
public interface IShoppingListRepository
{
    /// <summary>Loads any list by id, open or closed. Returns null if it does not exist.</summary>
    Task<ShoppingList?> GetAsync(ShoppingListId listId, CancellationToken cancellationToken);

    /// <summary>Returns the owner's open list, or null if the owner has none yet.</summary>
    Task<ShoppingList?> FindOwnOpenListAsync(UserId owner, CancellationToken cancellationToken);

    /// <summary>Returns every open list the user owns or was given access to.</summary>
    Task<IReadOnlyList<ShoppingList>> FindAccessibleOpenListsAsync(UserId user, CancellationToken cancellationToken);

    /// <summary>Returns every closed list the user was a member of when it closed (owner or shared with), newest first.</summary>
    Task<IReadOnlyList<ShoppingList>> FindClosedListsAsync(UserId user, CancellationToken cancellationToken);

    /// <summary>
    /// Stages the list's uncommitted events. Works for a new list (its ShoppingListOpened event is uncommitted)
    /// and an existing one. Nothing is durable until <see cref="IUnitOfWork.CommitAsync"/> is called.
    /// </summary>
    Task SaveAsync(ShoppingList list, CancellationToken cancellationToken);
}
