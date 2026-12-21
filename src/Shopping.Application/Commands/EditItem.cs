using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

/// <summary>Name and quantity are both optional: omitted values keep their current value. At least one is required.</summary>
public sealed record EditItemCommand(ShoppingListId ListId, ItemId ItemId, UserId By, string? Name, int? Quantity);

public sealed class EditItemHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(EditItemCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Name is null && command.Quantity is null)
            throw new ArgumentException("Give a new name, a new quantity, or both.");

        var list = await ListCommandSupport.LoadAsync(lists, command.ListId, cancellationToken);

        list.EditItem(
            command.ItemId,
            command.Name is null ? null : ItemName.Create(command.Name),
            command.Quantity is { } amount ? new Quantity(amount) : null,
            command.By,
            timeProvider.GetUtcNow());

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
