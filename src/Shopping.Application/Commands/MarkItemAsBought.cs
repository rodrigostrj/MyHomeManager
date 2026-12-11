using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record MarkItemAsBoughtCommand(ShoppingListId ListId, ItemId ItemId, UserId By);

public sealed class MarkItemAsBoughtHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(MarkItemAsBoughtCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.MarkAsBought(command.ItemId, command.By, timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
