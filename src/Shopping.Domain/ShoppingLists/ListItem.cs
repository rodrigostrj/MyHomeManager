using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>
/// An item in a shopping list. Only the <see cref="ShoppingList"/> aggregate changes it.
/// </summary>
public sealed class ListItem
{
    internal ListItem(
        ItemId id,
        ItemName name,
        Quantity quantity,
        UserId addedBy,
        ShoppingListId? carriedOverFrom)
    {
        Id = id;
        Name = name;
        Quantity = quantity;
        AddedBy = addedBy;
        CarriedOverFrom = carriedOverFrom;
    }

    public ItemId Id { get; }

    public ItemName Name { get; private set; }

    public Quantity Quantity { get; private set; }

    public ItemStatus Status { get; private set; } = ItemStatus.Pending;

    public UserId AddedBy { get; }

    public UserId? BoughtBy { get; private set; }

    /// <summary>The previous list this item was carried over from, if any.</summary>
    public ShoppingListId? CarriedOverFrom { get; }

    internal void SetQuantity(Quantity quantity) => Quantity = quantity;

    internal void Edit(ItemName name, Quantity quantity)
    {
        Name = name;
        Quantity = quantity;
    }

    internal void MarkBought(UserId by)
    {
        Status = ItemStatus.Bought;
        BoughtBy = by;
    }

    internal void UndoBought()
    {
        Status = ItemStatus.Pending;
        BoughtBy = null;
    }
}
