using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Queries;

/// <summary>A flat, primitive view of a list, ready for any adapter to render.</summary>
public sealed record ListResult(
    Guid ListId,
    int Number,
    Guid OwnerId,
    IReadOnlyList<Guid> SharedWith,
    IReadOnlyList<ListItemResult> Items);

public sealed record ListItemResult(
    Guid ItemId,
    string Name,
    int Quantity,
    string Status,
    Guid AddedBy,
    Guid? BoughtBy);

internal static class ListViews
{
    public static ListResult ToResult(ShoppingList list) =>
        new(
            list.Id.Value,
            list.Number,
            list.OwnerId.Value,
            list.SharedWith.Select(user => user.Value).ToList(),
            list.Items.Select(item => new ListItemResult(
                item.Id.Value,
                item.Name.Value,
                item.Quantity.Value,
                item.Status.ToString(),
                item.AddedBy.Value,
                item.BoughtBy?.Value)).ToList());
}
