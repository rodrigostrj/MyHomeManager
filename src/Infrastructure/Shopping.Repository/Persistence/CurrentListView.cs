namespace Shopping.Repository.Persistence;

/// <summary>
/// Projection: an owner's open list. Keyed by the owner, so the database allows only
/// one row per owner, which enforces "exactly one open list per owner".
/// </summary>
public sealed class CurrentListView
{
    /// <summary>The owner's user id.</summary>
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public int Number { get; set; }
}
