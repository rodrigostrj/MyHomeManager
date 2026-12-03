namespace Shopping.Domain.ShoppingLists;

public enum ItemStatus
{
    /// <summary>Not bought yet.</summary>
    Pending,

    /// <summary>Marked as bought during the trip. Stays visible until the list is closed.</summary>
    Bought
}
