namespace Shopping.Domain.ShoppingLists;

/// <summary>Identifies one shopping cycle (one list).</summary>
public readonly record struct ShoppingListId(Guid Value)
{
    public static ShoppingListId New() => new(Guid.CreateVersion7());
}

/// <summary>
/// Identifies an item within its list. Scoped by list: the same name can appear twice
/// in one list (bought, then needed again).
/// </summary>
public readonly record struct ItemId(Guid Value)
{
    public static ItemId New() => new(Guid.CreateVersion7());
}
