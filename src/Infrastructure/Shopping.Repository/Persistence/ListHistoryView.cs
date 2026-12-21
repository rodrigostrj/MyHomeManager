namespace Shopping.Repository.Persistence;

/// <summary>
/// Projection: one row per closed list, with everyone who could see it when it closed (owner included).
/// It answers "which closed lists can this user see" for the history. Written once, when the list closes.
/// Closed lists recorded before this projection existed have no row and do not appear in the history.
/// </summary>
public sealed class ListHistoryView
{
    /// <summary>The list's id.</summary>
    public Guid Id { get; set; }

    public Guid[] Members { get; set; } = [];
}
