using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record UndoItemBoughtCommand(HouseholdId HouseholdId, ItemId ItemId, MemberId By);

public sealed class UndoItemBoughtHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(UndoItemBoughtCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var list = await OpenListResolver.GetOrOpenAsync(lists, command.HouseholdId, at, cancellationToken);

        list.UndoBought(command.ItemId, command.By, at);

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
