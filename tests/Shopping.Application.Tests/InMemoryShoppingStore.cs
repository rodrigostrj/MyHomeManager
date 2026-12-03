using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Application.Tests;

/// <summary>
/// Fake persistence implementing both ports. Events are staged by SaveAsync and only become
/// visible to readers after CommitAsync, like a real transaction.
/// </summary>
internal sealed class InMemoryShoppingStore : IShoppingListRepository, IUnitOfWork
{
    private readonly Dictionary<ShoppingListId, List<IDomainEvent>> _committed = [];
    private readonly Dictionary<ShoppingListId, List<IDomainEvent>> _staged = [];

    public int CommitCount { get; private set; }

    public Task<ShoppingList?> FindOpenListAsync(HouseholdId householdId, CancellationToken cancellationToken)
    {
        var open = _committed.Values
            .Select(ShoppingList.Replay)
            .FirstOrDefault(list => list.HouseholdId == householdId && list.Status == ListStatus.Open);

        return Task.FromResult(open);
    }

    public Task SaveAsync(ShoppingList list, CancellationToken cancellationToken)
    {
        if (!_staged.TryGetValue(list.Id, out var events))
            _staged[list.Id] = events = [];

        events.AddRange(list.UncommittedEvents);
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        foreach (var (id, events) in _staged)
        {
            if (!_committed.TryGetValue(id, out var stream))
                _committed[id] = stream = [];

            stream.AddRange(events);
        }

        _staged.Clear();
        CommitCount++;
        return Task.CompletedTask;
    }

    /// <summary>All committed lists of a household, in the order they were opened.</summary>
    public IReadOnlyList<ShoppingList> ListsOf(HouseholdId householdId) =>
        _committed.Values
            .Select(ShoppingList.Replay)
            .Where(list => list.HouseholdId == householdId)
            .OrderBy(list => list.Number)
            .ToList();
}
