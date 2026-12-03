using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record MarkItemAsBoughtCommand(HouseholdId HouseholdId, ItemId ItemId, MemberId BoughtBy);

public sealed class MarkItemAsBoughtHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(MarkItemAsBoughtCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var list = await OpenListResolver.GetOrOpenAsync(lists, command.HouseholdId, at, cancellationToken);

        list.MarkAsBought(command.ItemId, command.BoughtBy, at);

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
