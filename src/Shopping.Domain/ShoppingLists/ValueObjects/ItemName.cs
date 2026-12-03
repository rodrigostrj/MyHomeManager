using System.Globalization;
using System.Text;

namespace Shopping.Domain.ShoppingLists.ValueObjects;

/// <summary>
/// The name of an item, stored as the household typed it (trimmed).
/// Equality ignores case and accents: "Café" equals "cafe".
/// </summary>
public readonly struct ItemName : IEquatable<ItemName>
{
    public const int MaxLength = 100;

    private readonly string? _comparisonKey;

    private ItemName(string value, string comparisonKey)
    {
        Value = value;
        _comparisonKey = comparisonKey;
    }

    public string Value { get; }

    public static ItemName Create(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
            throw new ArgumentException("Item name cannot be empty.", nameof(value));

        if (trimmed.Length > MaxLength)
            throw new ArgumentException($"Item name cannot exceed {MaxLength} characters.", nameof(value));

        return new ItemName(trimmed, ComparisonKeyOf(trimmed));
    }

    public bool Equals(ItemName other) =>
        string.Equals(_comparisonKey, other._comparisonKey, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is ItemName other && Equals(other);

    public override int GetHashCode() => _comparisonKey?.GetHashCode() ?? 0;

    public override string ToString() => Value;

    public static bool operator ==(ItemName left, ItemName right) => left.Equals(right);

    public static bool operator !=(ItemName left, ItemName right) => !left.Equals(right);

    private static string ComparisonKeyOf(string value)
    {
        // Decompose accented letters and drop the combining marks, then fold case.
        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().ToUpperInvariant();
    }
}
