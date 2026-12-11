using Shopping.Application.Ports;
using Shopping.Domain.Common;

namespace Shopping.Application.Queries;

public sealed record GetCurrentListQuery(UserId Owner);

public sealed class GetCurrentListHandler(IShoppingListRepository lists)
{
    /// <summary>Returns the owner's own open list, or null if the owner has none yet.</summary>
    public async Task<ListResult?> HandleAsync(GetCurrentListQuery query, CancellationToken cancellationToken = default)
    {
        var list = await lists.FindOwnOpenListAsync(query.Owner, cancellationToken);

        return list is null ? null : ListViews.ToResult(list);
    }
}
