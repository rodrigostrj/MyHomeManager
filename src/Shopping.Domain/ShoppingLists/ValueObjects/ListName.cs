namespace Shopping.Domain.ShoppingLists.ValueObjects;

/// <summary>The name of a shopping list, e.g. "Weekly shop". New lists start as <see cref="Default"/>.</summary>
public readonly record struct ListName
{
    public const int MaxLength = 60;

    public const string DefaultValue = "My List";

    public ListName(string name)
    {
        var trimmed = name?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
            throw new ArgumentException("List name cannot be empty.", nameof(name));

        if (trimmed.Length > MaxLength)
            throw new ArgumentException($"List name cannot exceed {MaxLength} characters.", nameof(name));

        Value = trimmed;
    }

    public string Value { get; }

    public static ListName Default => new(DefaultValue);

    public override string ToString() => Value;
}
