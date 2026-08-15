namespace MusicDistribution.Application.Interfaces;

/// <summary>
/// Password hashing, declared here and implemented in Infrastructure so the
/// Application layer never depends on a particular algorithm.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Verifies a candidate password against a stored hash. Implementations
    /// must compare in constant time - a comparison that returns early on the
    /// first differing byte leaks the hash one byte at a time.
    /// </summary>
    bool Verify(string password, string passwordHash);
}
