using Shopping.Domain.ShoppingLists;

namespace Shopping.Domain.Common;

/// <summary>
/// A fact that happened inside an aggregate. Every event belongs to one shopping list
/// and records when it happened.
/// </summary>
public interface IDomainEvent
{
    ShoppingListId ListId { get; }

    DateTimeOffset At { get; }
}
