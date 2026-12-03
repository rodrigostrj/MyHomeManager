using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.ShoppingLists;

/// <summary>
/// Decides whether an item may be added. Every addition goes through a policy.
/// The MVP accepts everything; approval rules can be added later without changing the aggregate.
/// </summary>
public interface IItemAdditionPolicy
{
    bool CanAdd(ShoppingList list, ItemName name, Quantity quantity, MemberId requestedBy);
}

public sealed class AcceptAllItemAdditions : IItemAdditionPolicy
{
    public static readonly AcceptAllItemAdditions Instance = new();

    private AcceptAllItemAdditions()
    {
    }

    public bool CanAdd(ShoppingList list, ItemName name, Quantity quantity, MemberId requestedBy) => true;
}
