using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MusicDistribution.IntegrationTests;

public static class TestClientExtensions
{
    public const string AdminEmail = "admin@musicdistribution.local";
    public const string AdminPassword = "Admin#2026";

    public const string ViewerEmail = "viewer@musicdistribution.local";
    public const string ViewerPassword = "Viewer#2026";

    public static async Task<HttpClient> AuthenticateAsAdminAsync(
        this HttpClient client) =>
        await client.AuthenticateAsync(AdminEmail, AdminPassword);

    public static async Task<HttpClient> AuthenticateAsViewerAsync(
        this HttpClient client) =>
        await client.AuthenticateAsync(ViewerEmail, ViewerPassword);

    private static async Task<HttpClient> AuthenticateAsync(
        this HttpClient client,
        string email,
        string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });

        response.EnsureSuccessStatusCode();

        var body = await response.Content
            .ReadFromJsonAsync<LoginPayload>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!.Token);

        return client;
    }

    public sealed record LoginPayload(
        string Token,
        DateTime ExpiresAt,
        string Email,
        string Role);
}
