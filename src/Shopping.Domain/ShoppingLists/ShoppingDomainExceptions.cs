using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>Base type for business rule violations raised by the shopping domain.</summary>
public abstract class ShoppingDomainException(string message) : Exception(message);

public sealed class ListNotFoundException(ShoppingListId listId)
    : ShoppingDomainException($"Shopping list {listId.Value} was not found.");

public sealed class NotAListMemberException(ShoppingListId listId)
    : ShoppingDomainException($"You do not have access to shopping list {listId.Value}.");

public sealed class OnlyOwnerException(ShoppingListId listId)
    : ShoppingDomainException($"Only the owner can share or unshare shopping list {listId.Value}.");

public sealed class ListClosedException(ShoppingListId listId)
    : ShoppingDomainException($"Shopping list {listId.Value} is closed.");

public sealed class ItemNotFoundException(ItemId itemId)
    : ShoppingDomainException($"Item {itemId.Value} was not found in this list.");

public sealed class ItemNotPendingException(ItemId itemId)
    : ShoppingDomainException($"Item {itemId.Value} is not pending. Undo the purchase first if it was bought.");

public sealed class ItemNotBoughtException(ItemId itemId)
    : ShoppingDomainException($"Item {itemId.Value} is not bought.");

public sealed class DuplicateItemNameException(ItemName name)
    : ShoppingDomainException($"An item named '{name}' is already pending on this list.");

public sealed class NothingBoughtException()
    : ShoppingDomainException("Nothing has been bought yet. A list cannot be closed empty.");

public sealed class ItemAdditionRejectedException(ItemName name)
    : ShoppingDomainException($"Adding '{name}' was rejected by the item addition policy.");
