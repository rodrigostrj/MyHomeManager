using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record UndoItemBoughtCommand(ShoppingListId ListId, ItemId ItemId, UserId By);

public sealed class UndoItemBoughtHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(UndoItemBoughtCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.UndoBought(command.ItemId, command.By, timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
