namespace Shopping.Domain.ShoppingLists.ValueObjects;

/// <summary>Where the shopping happened, e.g. "Corner Market". A name in the MVP.</summary>
public readonly record struct Store
{
    public const int MaxLength = 100;

    public Store(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Store name cannot be empty.", nameof(name));

        var trimmed = name.Trim();

        if (trimmed.Length > MaxLength)
            throw new ArgumentException($"Store name cannot exceed {MaxLength} characters.", nameof(name));

        Name = trimmed;
    }

    public string Name { get; }

    public override string ToString() => Name;
}
