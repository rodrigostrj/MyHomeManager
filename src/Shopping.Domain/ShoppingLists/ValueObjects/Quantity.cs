namespace Shopping.Domain.ShoppingLists.ValueObjects;

/// <summary>
/// A whole number of units, from 1 to <see cref="Max"/>. There is no unit in the MVP, so quantities
/// can always be summed. Adding to an item that already has a quantity cannot exceed the maximum either.
/// </summary>
public readonly record struct Quantity
{
    public const int Max = 100;

    public Quantity(int value)
    {
        if (value < 1 || value > Max)
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Quantity must be between 1 and {Max}.");

        Value = value;
    }

    public int Value { get; }

    public static Quantity One => new(1);

    public Quantity Add(Quantity other) => new(checked(Value + other.Value));
}
