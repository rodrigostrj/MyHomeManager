namespace Shopping.Repository.Persistence;

/// <summary>
/// Projection: one row per (open list, user with access to it), owner included.
/// It answers "which open lists can this user see". Rows exist only while the list is open.
/// </summary>
public sealed class ListMembershipView
{
    /// <summary>Deterministic from the list and the user, so each pair has exactly one row.</summary>
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public Guid UserId { get; set; }
}
