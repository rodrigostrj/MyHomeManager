namespace Shopping.Domain.ShoppingLists.ValueObjects;

/// <summary>
/// A whole number of units, at least 1. There is no unit in the MVP, so quantities
/// can always be summed.
/// </summary>
public readonly record struct Quantity
{
    public Quantity(int value)
    {
        if (value < 1)
            throw new ArgumentOutOfRangeException(nameof(value), value, "Quantity must be at least 1.");

        Value = value;
    }

    public int Value { get; }

    public static Quantity One => new(1);

    public Quantity Add(Quantity other) => new(checked(Value + other.Value));
}
