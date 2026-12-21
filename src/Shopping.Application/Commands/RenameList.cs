using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

public sealed record RenameListCommand(ShoppingListId ListId, UserId By, string Name);

public sealed class RenameListHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(RenameListCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.Rename(new ListName(command.Name), command.By, timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
