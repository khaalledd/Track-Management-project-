namespace MusicDistribution.Domain.Identity;

/// <summary>
/// The roles a user account can hold. Kept as constants rather than an enum
/// because they travel as JWT claim values, and a claim is a string.
/// </summary>
public static class Roles
{
    /// <summary>May create artists and tracks, and move tracks through the release lifecycle.</summary>
    public const string Admin = "Admin";

    /// <summary>Read-only. Exists so the Admin policy has something to actually reject.</summary>
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyCollection<string> All = [Admin, Viewer];

    public static bool IsKnown(string role) =>
        All.Contains(role, StringComparer.Ordinal);
}
