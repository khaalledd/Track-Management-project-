namespace MusicDistribution.Application.DTOs.Auth;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Returned so a client can hide actions it is not allowed to take. The
    /// API still enforces the role on every request - this is a convenience
    /// for the UI, not a security boundary.
    /// </summary>
    public string Role { get; set; } = string.Empty;
}
