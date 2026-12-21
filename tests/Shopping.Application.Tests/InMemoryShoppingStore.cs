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

    public Task<ShoppingList?> GetAsync(ShoppingListId listId, CancellationToken cancellationToken) =>
        Task.FromResult(_committed.TryGetValue(listId, out var events) ? ShoppingList.Replay(events) : null);

    public Task<ShoppingList?> FindOwnOpenListAsync(UserId owner, CancellationToken cancellationToken) =>
        Task.FromResult(OpenLists().FirstOrDefault(list => list.OwnerId == owner));

    public Task<IReadOnlyList<ShoppingList>> FindAccessibleOpenListsAsync(UserId user, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ShoppingList>>(OpenLists().Where(list => list.CanAccess(user)).ToList());

    public Task<IReadOnlyList<ShoppingList>> FindClosedListsAsync(UserId user, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ShoppingList>>(
            _committed.Values
                .Select(ShoppingList.Replay)
                .Where(list => list.Status == ListStatus.Closed && list.CanAccess(user))
                .OrderByDescending(list => list.ClosedAt)
                .ToList());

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

    /// <summary>All committed lists of an owner, oldest first.</summary>
    public IReadOnlyList<ShoppingList> ListsOf(UserId owner) =>
        _committed.Values
            .Select(ShoppingList.Replay)
            .Where(list => list.OwnerId == owner)
            .OrderBy(list => list.Number)
            .ToList();

    private IEnumerable<ShoppingList> OpenLists() =>
        _committed.Values.Select(ShoppingList.Replay).Where(list => list.Status == ListStatus.Open);
}
