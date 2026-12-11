using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Queries;

public sealed record GetListQuery(ShoppingListId ListId, UserId By);

public sealed class GetListHandler(IShoppingListRepository lists)
{
    /// <summary>Returns any list the user can access, open or closed.</summary>
    public async Task<ListResult> HandleAsync(GetListQuery query, CancellationToken cancellationToken = default)
    {
        var list = await lists.GetAsync(query.ListId, cancellationToken) ?? throw new ListNotFoundException(query.ListId);

        if (!list.CanAccess(query.By))
            throw new NotAListMemberException(query.ListId);

        return ListViews.ToResult(list);
    }
}
