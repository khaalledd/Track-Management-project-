using MusicDistribution.Application.DTOs.Auth;
using MusicDistribution.Application.Interfaces;

namespace MusicDistribution.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserAccountRepository _userAccountRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAccessTokenGenerator _accessTokenGenerator;

    public AuthService(
        IUserAccountRepository userAccountRepository,
        IPasswordHasher passwordHasher,
        IAccessTokenGenerator accessTokenGenerator)
    {
        _userAccountRepository = userAccountRepository;
        _passwordHasher = passwordHasher;
        _accessTokenGenerator = accessTokenGenerator;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request)
    {
        var user = await _userAccountRepository.GetByEmailAsync(
            request.Email);

        // A missing account and a wrong password produce the same null result
        // on purpose. Telling the caller which one it was hands an attacker a
        // way to enumerate valid email addresses.
        if (user == null)
        {
            return null;
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        var (token, expiresAt) = _accessTokenGenerator.Generate(user);

        return new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            Email = user.Email,
            Role = user.Role
        };
    }
}
