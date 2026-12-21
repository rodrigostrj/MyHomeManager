using Shopping.Application.Ports;
using Shopping.Domain.Common;

namespace Shopping.Application.Queries;

public sealed record GetHistoryQuery(UserId By);

public sealed class GetHistoryHandler(IShoppingListRepository lists)
{
    /// <summary>Every closed list the user owned or was shared with when it closed, newest first.</summary>
    public async Task<IReadOnlyList<ListResult>> HandleAsync(GetHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var closed = await lists.FindClosedListsAsync(query.By, cancellationToken);

        return closed.Select(ListViews.ToResult).ToList();
    }
}
