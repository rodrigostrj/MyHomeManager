using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Domain.Tests;

public class ItemNameTests
{
    [Fact]
    public void Create_TrimsSurroundingWhitespace()
    {
        Assert.Equal("Milk", ItemName.Create("  Milk  ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_EmptyOrBlank_Throws(string? value)
    {
        Assert.Throws<ArgumentException>(() => ItemName.Create(value));
    }

    [Fact]
    public void Create_TooLong_Throws()
    {
        var tooLong = new string('a', ItemName.MaxLength + 1);

        Assert.Throws<ArgumentException>(() => ItemName.Create(tooLong));
    }

    [Fact]
    public void Create_AtMaxLength_IsAccepted()
    {
        var atMax = new string('a', ItemName.MaxLength);

        Assert.Equal(atMax, ItemName.Create(atMax).Value);
    }

    [Theory]
    [InlineData("Café", "cafe")]
    [InlineData("Milk", "MILK")]
    [InlineData("  Pão ", "pao")]
    public void Equality_IgnoresCaseAndAccents(string first, string second)
    {
        var a = ItemName.Create(first);
        var b = ItemName.Create(second);

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentNames_AreNotEqual()
    {
        Assert.False(ItemName.Create("Milk") == ItemName.Create("Bread"));
    }

    [Fact]
    public void Value_KeepsOriginalSpellingForDisplay()
    {
        Assert.Equal("Café", ItemName.Create("Café").Value);
    }
}

public class QuantityTests
{
    [Fact]
    public void Create_ZeroOrNegative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(-1));
    }

    [Fact]
    public void Create_AboveMaximum_Throws()
    {
        Assert.Equal(100, Quantity.Max);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(Quantity.Max + 1));
    }

    [Fact]
    public void Create_AtMaximum_IsAccepted()
    {
        Assert.Equal(Quantity.Max, new Quantity(Quantity.Max).Value);
    }

    [Fact]
    public void Add_BeyondMaximum_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(60).Add(new Quantity(41)));
    }

    [Fact]
    public void One_IsOne()
    {
        Assert.Equal(1, Quantity.One.Value);
    }

    [Fact]
    public void Add_SumsQuantities()
    {
        Assert.Equal(new Quantity(5), new Quantity(2).Add(new Quantity(3)));
    }
}
