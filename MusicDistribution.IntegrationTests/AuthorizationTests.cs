using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace MusicDistribution.IntegrationTests;

public class AuthorizationTests : IClassFixture<MusicDistributionApiFactory>
{
    private readonly MusicDistributionApiFactory _factory;

    public AuthorizationTests(MusicDistributionApiFactory factory) =>
        _factory = factory;

    [Theory]
    [InlineData("/api/tracks")]
    [InlineData("/api/tracks/1")]
    [InlineData("/api/artists")]
    [InlineData("/api/dsps")]
    public async Task Reads_are_open_to_anonymous_callers(string route)
    {
        var response = await _factory.CreateClient().GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task An_anonymous_write_is_rejected_with_401()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/tracks/1/distribute",
            new { dspIds = new[] { 1 } });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The role used to be written into the token and never checked, so any
    // authenticated caller could distribute. The Viewer account exists to keep
    // that from regressing: it authenticates, and is still refused.
    [Fact]
    public async Task A_viewer_is_authenticated_but_refused_with_403()
    {
        var client = await _factory.CreateClient().AuthenticateAsViewerAsync();

        var response = await client.PostAsJsonAsync(
            "/api/tracks/1/distribute",
            new { dspIds = new[] { 1 } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_viewer_cannot_create_an_artist()
    {
        var client = await _factory.CreateClient().AuthenticateAsViewerAsync();

        var response = await client.PostAsJsonAsync(
            "/api/artists",
            new { name = "Blocked", email = "b@example.com", country = "UK" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_admin_may_write()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var response = await client.PostAsJsonAsync(
            "/api/artists",
            new { name = "Allowed", email = "a@example.com", country = "UK" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("admin@example.com", "Password123!")]   // the old hard-coded pair
    [InlineData(TestClientExtensions.AdminEmail, "wrong-password")]
    [InlineData("nobody@example.com", TestClientExtensions.AdminPassword)]
    public async Task Bad_credentials_are_rejected(string email, string password)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_malformed_email_is_a_400_not_a_401()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new { email = "not-an-email", password = "whatever" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_reports_the_role_so_a_client_can_hide_actions()
    {
        var client = _factory.CreateClient();

        var admin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = TestClientExtensions.AdminEmail,
                password = TestClientExtensions.AdminPassword
            });

        var payload = await admin.Content
            .ReadFromJsonAsync<TestClientExtensions.LoginPayload>();

        Assert.Equal("Admin", payload!.Role);
        Assert.Equal(TestClientExtensions.AdminEmail, payload.Email);
        Assert.NotEmpty(payload.Token);
    }
}
