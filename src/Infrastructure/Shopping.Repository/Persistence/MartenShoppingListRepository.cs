using Marten;
using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Repository.Persistence;

/// <summary>
/// Event-sourced repository on Marten. One stream per list. The projections (the owner's open list and
/// the membership rows) are updated in the same session, so they commit together with the events.
/// </summary>
internal sealed class MartenShoppingListRepository(IDocumentSession session) : IShoppingListRepository
{
    // Stream versions of the lists loaded or created in this session, for optimistic concurrency.
    private readonly Dictionary<ShoppingListId, long> _versions = [];

    // Owners whose open list was closed in this session, so their projection row is replaced.
    private readonly HashSet<UserId> _closedInSession = [];

    public async Task<ShoppingList?> GetAsync(ShoppingListId listId, CancellationToken cancellationToken)
    {
        var stream = await session.Events.FetchStreamAsync(listId.Value, token: cancellationToken);

        if (stream.Count == 0)
            return null;

        // Remember the version we loaded, so the next save appends with optimistic concurrency.
        _versions[listId] = stream[^1].Version;
        return Load(stream);
    }

    public async Task<ShoppingList?> FindOwnOpenListAsync(UserId owner, CancellationToken cancellationToken)
    {
        var current = await session.LoadAsync<CurrentListView>(owner.Value, cancellationToken);

        if (current is null)
            return null;

        return await GetAsync(new ShoppingListId(current.ListId), cancellationToken);
    }

    public async Task<IReadOnlyList<ShoppingList>> FindAccessibleOpenListsAsync(UserId user, CancellationToken cancellationToken)
    {
        var memberships = await session.Query<ListMembershipView>()
            .Where(membership => membership.UserId == user.Value)
            .ToListAsync(cancellationToken);

        var lists = new List<ShoppingList>();

        foreach (var membership in memberships)
        {
            var list = await GetAsync(new ShoppingListId(membership.ListId), cancellationToken);

            if (list is not null && list.Status == ListStatus.Open)
                lists.Add(list);
        }

        return lists;
    }

    public async Task<IReadOnlyList<ShoppingList>> FindClosedListsAsync(UserId user, CancellationToken cancellationToken)
    {
        var history = await session.Query<ListHistoryView>()
            .Where(entry => entry.Members.Contains(user.Value))
            .ToListAsync(cancellationToken);

        var lists = new List<ShoppingList>();

        foreach (var entry in history)
        {
            var list = await GetAsync(new ShoppingListId(entry.Id), cancellationToken);

            if (list is not null && list.Status == ListStatus.Closed)
                lists.Add(list);
        }

        return lists.OrderByDescending(list => list.ClosedAt).ToList();
    }

    public Task SaveAsync(ShoppingList list, CancellationToken cancellationToken)
    {
        var events = list.UncommittedEvents.Cast<object>().ToArray();
        var isNewStream = !_versions.TryGetValue(list.Id, out var version);

        if (isNewStream)
        {
            session.Events.StartStream(list.Id.Value, events);
            _versions[list.Id] = events.Length;
        }
        else
        {
            session.Events.Append(list.Id.Value, version + events.Length, events);
            _versions[list.Id] = version + events.Length;
        }

        if (list.Status == ListStatus.Closed)
        {
            _closedInSession.Add(list.OwnerId);
            RemoveMemberships(list, list.Id, [list.OwnerId, .. list.SharedWith]);
            session.Store(new ListHistoryView
            {
                Id = list.Id.Value,
                Members = [list.OwnerId.Value, .. list.SharedWith.Select(user => user.Value)]
            });
            return Task.CompletedTask;
        }

        SaveMemberships(list, events);
        SaveOwnOpenList(list, isNewStream);

        return Task.CompletedTask;
    }

    private static ShoppingList Load(IReadOnlyList<JasperFx.Events.IEvent> stream)
    {
        var list = ShoppingList.Replay(stream.Select(@event => (IDomainEvent)@event.Data));

        return list;
    }

    private void SaveOwnOpenList(ShoppingList list, bool isNewStream)
    {
        var view = new CurrentListView
        {
            Id = list.OwnerId.Value,
            ListId = list.Id.Value,
            Number = list.Number
        };

        // Insert fails if another open list was created concurrently for this owner.
        // Store replaces the row when this owner's previous list was closed in this session.
        if (isNewStream && !_closedInSession.Contains(list.OwnerId))
            session.Insert(view);
        else
            session.Store(view);
    }

    private void SaveMemberships(ShoppingList list, object[] events)
    {
        foreach (var user in new[] { list.OwnerId }.Concat(list.SharedWith))
            session.Store(MembershipOf(list.Id, user));

        foreach (var unshared in events.OfType<ListUnshared>())
            session.Delete<ListMembershipView>(MembershipKey(list.Id, unshared.RemovedUser));
    }

    private void RemoveMemberships(ShoppingList list, ShoppingListId listId, IEnumerable<UserId> users)
    {
        foreach (var user in users)
            session.Delete<ListMembershipView>(MembershipKey(listId, user));
    }

    private static ListMembershipView MembershipOf(ShoppingListId listId, UserId user) =>
        new()
        {
            Id = MembershipKey(listId, user),
            ListId = listId.Value,
            UserId = user.Value
        };

    private static Guid MembershipKey(ShoppingListId listId, UserId user) =>
        UuidV5.Create(listId.Value, user.ToString());
}
