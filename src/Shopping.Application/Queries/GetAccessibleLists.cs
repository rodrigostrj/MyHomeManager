using Shopping.Application.Ports;
using Shopping.Domain.Common;

namespace Shopping.Application.Queries;

public sealed record GetAccessibleListsQuery(UserId By);

public sealed class GetAccessibleListsHandler(IShoppingListRepository lists)
{
    /// <summary>Returns every open list the user owns or was given access to.</summary>
    public async Task<IReadOnlyList<ListResult>> HandleAsync(GetAccessibleListsQuery query, CancellationToken cancellationToken = default)
    {
        var found = await lists.FindAccessibleOpenListsAsync(query.By, cancellationToken);

        return found.Select(ListViews.ToResult).ToList();
    }
}
