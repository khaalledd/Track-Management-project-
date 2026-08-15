using Microsoft.AspNetCore.Identity;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Infrastructure.Security;

/// <summary>
/// Wraps ASP.NET Core Identity's password hasher: PBKDF2-HMAC-SHA512,
/// 100k iterations, per-password salt, constant-time comparison.
/// Hand-rolling this is the classic way to get it subtly wrong, so the only
/// job here is to adapt it to the Application-layer interface.
/// </summary>
public class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<UserAccount> _hasher = new();

    public string Hash(string password) =>
        _hasher.HashPassword(user: null!, password);

    public bool Verify(string password, string passwordHash)
    {
        var result = _hasher.VerifyHashedPassword(
            user: null!,
            hashedPassword: passwordHash,
            providedPassword: password);

        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
