using Microsoft.Extensions.Options;

namespace MusicDistribution.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 is no stronger than its key; 256 bits is the floor.</summary>
    public const int MinimumKeyBytes = 32;

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 60;
}

/// <summary>
/// Fails startup rather than the first login when the JWT settings are
/// unusable. A misconfigured signing key that only shows up when someone
/// tries to log in is a much worse failure than the app refusing to boot.
/// </summary>
public class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Key))
        {
            failures.Add(
                "Jwt:Key is required. Set it with " +
                "'dotnet user-secrets set \"Jwt:Key\" \"<random value>\"' " +
                "or the Jwt__Key environment variable.");
        }
        else if (System.Text.Encoding.UTF8.GetByteCount(options.Key) < JwtOptions.MinimumKeyBytes)
        {
            failures.Add(
                $"Jwt:Key must be at least {JwtOptions.MinimumKeyBytes} bytes.");
        }

        if (options.ExpiresMinutes is < 1 or > 1440)
        {
            failures.Add("Jwt:ExpiresMinutes must be between 1 and 1440.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
