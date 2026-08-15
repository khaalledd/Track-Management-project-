using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Identity;
using Xunit;

namespace MusicDistribution.UnitTests.Domain;

public class UserAccountTests
{
    [Fact]
    public void Email_is_stored_lowercase_so_lookups_do_not_depend_on_collation()
    {
        var user = new UserAccount(
            "  Admin@MusicDistribution.Local ",
            "hash",
            Roles.Admin);

        Assert.Equal("admin@musicdistribution.local", user.Email);
    }

    [Fact]
    public void An_unknown_role_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () => new UserAccount("a@b.com", "hash", "Superuser"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_account_needs_an_email(string email)
    {
        Assert.Throws<ArgumentException>(
            () => new UserAccount(email, "hash", Roles.Admin));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_account_needs_a_password_hash(string hash)
    {
        Assert.Throws<ArgumentException>(
            () => new UserAccount("a@b.com", hash, Roles.Admin));
    }

    [Fact]
    public void Both_seeded_roles_are_recognised()
    {
        Assert.True(Roles.IsKnown(Roles.Admin));
        Assert.True(Roles.IsKnown(Roles.Viewer));
        Assert.False(Roles.IsKnown("admin"));
    }
}
