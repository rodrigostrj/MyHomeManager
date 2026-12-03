namespace Shopping.Domain.Common;

/// <summary>Identifies the household that shares lists. One household in the MVP.</summary>
public readonly record struct HouseholdId(Guid Value)
{
    public static HouseholdId New() => new(Guid.CreateVersion7());
}

/// <summary>Identifies a person in the household who can act on lists.</summary>
public readonly record struct MemberId(Guid Value)
{
    public static MemberId New() => new(Guid.CreateVersion7());
}
