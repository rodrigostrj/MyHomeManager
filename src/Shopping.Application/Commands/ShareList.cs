using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Commands;

public sealed record ShareListCommand(ShoppingListId ListId, UserId By, UserId Target);

public sealed class ShareListHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(ShareListCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.Share(command.Target, command.By, timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
