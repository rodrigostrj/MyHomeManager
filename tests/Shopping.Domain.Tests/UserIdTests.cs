using Shopping.Domain.Common;

namespace Shopping.Domain.Tests;

public class UserIdTests
{
    [Fact]
    public void UuidV5_MatchesRfc4122TestVector()
    {
        // RFC 4122 / well-known vector: DNS namespace, name "www.example.com".
        var dnsNamespace = new Guid("6ba7b810-9dad-11d1-80b4-00c04fd430c8");

        var result = UuidV5.Create(dnsNamespace, "www.example.com");

        Assert.Equal(new Guid("2ed6657d-e927-568b-95e1-2665a8aea6a2"), result);
    }

    [Fact]
    public void FromEmail_IgnoresCaseAndSurroundingSpaces()
    {
        var a = UserId.FromEmail("Rodrigo.Souto@Gmail.com");
        var b = UserId.FromEmail("  rodrigo.souto@gmail.com ");

        Assert.Equal(a, b);
    }

    [Fact]
    public void FromEmail_DifferentEmails_GiveDifferentIds()
    {
        Assert.NotEqual(UserId.FromEmail("alice@example.com"), UserId.FromEmail("bob@example.com"));
    }

    [Fact]
    public void FromEmail_IsStableAcrossCalls()
    {
        Assert.Equal(UserId.FromEmail("alice@example.com"), UserId.FromEmail("alice@example.com"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public void FromEmail_InvalidInput_Throws(string email)
    {
        Assert.ThrowsAny<ArgumentException>(() => UserId.FromEmail(email));
    }
}
