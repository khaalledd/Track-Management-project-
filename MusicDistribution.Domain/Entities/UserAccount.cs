using MusicDistribution.Domain.Identity;

namespace MusicDistribution.Domain.Entities;

/// <summary>
/// A login. The entity stores a password <em>hash</em> and never the password
/// itself - nothing in the system, including this class, can recover the
/// original text. Hashing is done by the infrastructure layer, which owns the
/// choice of algorithm; the domain only insists that what it receives is not
/// the raw password.
/// </summary>
public class UserAccount
{
    public int Id { get; private set; }

    /// <summary>Stored lowercase so lookups are not collation-dependent.</summary>
    public string Email { get; private set; }

    public string PasswordHash { get; private set; }

    public string Role { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private UserAccount()
    {
        Email = string.Empty;
        PasswordHash = string.Empty;
        Role = string.Empty;
    }

    public UserAccount(
        string email,
        string passwordHash,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException(
                "A user account needs an email address.",
                nameof(email));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException(
                "A user account needs a password hash.",
                nameof(passwordHash));
        }

        if (!Roles.IsKnown(role))
        {
            throw new ArgumentException(
                $"'{role}' is not a known role.",
                nameof(role));
        }

        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Role = role;
        CreatedAt = DateTime.UtcNow;
    }
}
