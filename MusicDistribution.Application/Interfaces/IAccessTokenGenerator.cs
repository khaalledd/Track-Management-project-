using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Application.Interfaces;

/// <summary>
/// Issues an access token for a signed-in user. The Application layer states
/// that it needs a token and what goes in it; how that token is built and
/// signed is Infrastructure's problem.
/// </summary>
public interface IAccessTokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate(UserAccount user);
}
