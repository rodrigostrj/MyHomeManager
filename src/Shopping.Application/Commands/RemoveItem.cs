using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record RemoveItemCommand(HouseholdId HouseholdId, ItemId ItemId, MemberId RemovedBy);

public sealed class RemoveItemHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(RemoveItemCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var list = await OpenListResolver.GetOrOpenAsync(lists, command.HouseholdId, at, cancellationToken);

        list.RemoveItem(command.ItemId, command.RemovedBy, at);

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
