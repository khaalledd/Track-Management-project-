using MusicDistribution.Application.DTOs.Auth;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Application.Services;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Identity;
using Xunit;

namespace MusicDistribution.UnitTests.Application;

public class AuthServiceTests
{
    private const string KnownEmail = "admin@musicdistribution.local";
    private const string CorrectPassword = "Admin#2026";

    [Fact]
    public async Task An_unknown_email_returns_null()
    {
        var service = BuildService();

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = "nobody@example.com",
            Password = CorrectPassword
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task A_wrong_password_returns_null()
    {
        var service = BuildService();

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = KnownEmail,
            Password = "not-the-password"
        });

        Assert.Null(result);
    }

    // Both failures have to be indistinguishable from outside, or the endpoint
    // becomes a way to find out which email addresses exist.
    [Fact]
    public async Task A_missing_account_and_a_wrong_password_fail_identically()
    {
        var service = BuildService();

        var unknown = await service.LoginAsync(new LoginRequest
        {
            Email = "nobody@example.com",
            Password = CorrectPassword
        });

        var wrongPassword = await service.LoginAsync(new LoginRequest
        {
            Email = KnownEmail,
            Password = "not-the-password"
        });

        Assert.Equal(unknown, wrongPassword);
    }

    [Fact]
    public async Task Valid_credentials_return_a_token_with_the_users_role()
    {
        var service = BuildService();

        var result = await service.LoginAsync(new LoginRequest
        {
            Email = KnownEmail,
            Password = CorrectPassword
        });

        Assert.NotNull(result);
        Assert.Equal("issued-token", result!.Token);
        Assert.Equal(Roles.Admin, result.Role);
        Assert.Equal(KnownEmail, result.Email);
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task The_password_is_never_compared_directly_against_the_hash()
    {
        var hasher = new FakePasswordHasher();
        var service = BuildService(hasher);

        await service.LoginAsync(new LoginRequest
        {
            Email = KnownEmail,
            Password = CorrectPassword
        });

        Assert.True(hasher.VerifyWasCalled);
    }

    private static AuthService BuildService(
        FakePasswordHasher? hasher = null)
    {
        hasher ??= new FakePasswordHasher();

        var user = new UserAccount(
            KnownEmail,
            hasher.Hash(CorrectPassword),
            Roles.Admin);

        return new AuthService(
            new FakeUserAccountRepository(user),
            hasher,
            new FakeAccessTokenGenerator());
    }

    private sealed class FakeUserAccountRepository : IUserAccountRepository
    {
        private readonly UserAccount _user;

        public FakeUserAccountRepository(UserAccount user) => _user = user;

        public Task<UserAccount?> GetByEmailAsync(string email) =>
            Task.FromResult(
                string.Equals(email, _user.Email, StringComparison.OrdinalIgnoreCase)
                    ? _user
                    : null);
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public bool VerifyWasCalled { get; private set; }

        public string Hash(string password) => $"hashed::{password}";

        public bool Verify(string password, string passwordHash)
        {
            VerifyWasCalled = true;
            return passwordHash == $"hashed::{password}";
        }
    }

    private sealed class FakeAccessTokenGenerator : IAccessTokenGenerator
    {
        public (string Token, DateTime ExpiresAt) Generate(UserAccount user) =>
            ("issued-token", DateTime.UtcNow.AddMinutes(60));
    }
}
