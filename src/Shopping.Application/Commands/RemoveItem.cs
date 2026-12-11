using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record RemoveItemCommand(ShoppingListId ListId, ItemId ItemId, UserId By);

public sealed class RemoveItemHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(RemoveItemCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.RemoveItem(command.ItemId, command.By, timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
