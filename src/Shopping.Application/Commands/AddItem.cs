using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Application.Commands;

/// <summary>Raw input from an adapter (Alexa, chat, HTTP). Validation happens in the handler.</summary>
public sealed record AddItemCommand(HouseholdId HouseholdId, string Name, int? Quantity, MemberId AddedBy);

public sealed class AddItemHandler(
    IShoppingListRepository lists,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(AddItemCommand command, CancellationToken cancellationToken = default)
    {
        var at = timeProvider.GetUtcNow();
        var list = await OpenListResolver.GetOrOpenAsync(lists, command.HouseholdId, at, cancellationToken);

        list.AddItem(
            ItemName.Create(command.Name),
            command.AddedBy,
            at,
            command.Quantity is { } amount ? new Quantity(amount) : null);

        await lists.SaveAsync(list, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
