using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

/// <summary>Raw input from an adapter (web, Alexa, chat). Validation happens in the handler.</summary>
public sealed record AddItemCommand(ShoppingListId ListId, UserId By, string Name, int? Quantity);

public sealed class AddItemHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(AddItemCommand command, CancellationToken cancellationToken = default)
    {
        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.AddItem(
            ItemName.Create(command.Name),
            command.By,
            timeProvider.GetUtcNow(),
            command.Quantity is { } amount ? new Quantity(amount) : null);

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
