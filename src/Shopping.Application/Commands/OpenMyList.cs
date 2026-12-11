using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record OpenMyListCommand(UserId Owner);

/// <summary>
/// Returns the owner's open list, creating list number 1 if the owner has none yet.
/// Every later list is opened by <see cref="CloseShoppingListHandler"/>, so an owner always has at most one open list.
/// </summary>
public sealed class OpenMyListHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<ShoppingListId> HandleAsync(OpenMyListCommand command, CancellationToken cancellationToken = default)
    {
        var existing = await lists.FindOwnOpenListAsync(command.Owner, cancellationToken);

        if (existing is not null)
            return existing.Id;

        var first = ShoppingList.Open(command.Owner, 1, [], [], timeProvider.GetUtcNow());

        await lists.SaveAsync(first, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return first.Id;
    }
}
