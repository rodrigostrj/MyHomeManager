namespace Shopping.Domain.Common;

/// <summary>
/// Identifies a user. It is derived from the user's verified email, so every adapter (web, Alexa,
/// chat bots) gets the same id for the same person without a user table.
/// </summary>
public readonly record struct UserId(Guid Value)
{
    // Must never change: changing it changes every user id.
    private static readonly Guid EmailNamespace = new("3f6b1c2e-8a4d-4f0b-9c7e-5d2a1b0e9f10");

    public static UserId New() => new(Guid.CreateVersion7());

    /// <summary>The same email, in any letter case or with surrounding spaces, gives the same id.</summary>
    public static UserId FromEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var normalized = email.Trim().ToLowerInvariant();

        if (!normalized.Contains('@'))
            throw new ArgumentException("Not an email address.", nameof(email));

        return new UserId(UuidV5.Create(EmailNamespace, normalized));
    }

    public override string ToString() => Value.ToString();
}
