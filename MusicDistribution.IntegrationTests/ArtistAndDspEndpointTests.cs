using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace MusicDistribution.IntegrationTests;

public class ArtistAndDspEndpointTests
    : IClassFixture<MusicDistributionApiFactory>
{
    private readonly MusicDistributionApiFactory _factory;

    public ArtistAndDspEndpointTests(MusicDistributionApiFactory factory) =>
        _factory = factory;

    // Regression: CreatedAtAction pointed at GetAll, which takes no id, so the
    // Location header came back as a query string on the collection instead of
    // the URL of the new artist.
    [Fact]
    public async Task Creating_an_artist_returns_a_location_that_resolves()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var created = await client.PostAsJsonAsync(
            "/api/artists",
            new
            {
                name = "Location Header Test",
                email = "location@example.com",
                country = "Ireland"
            });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var location = created.Headers.Location;
        Assert.NotNull(location);

        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt32();

        Assert.Contains($"/api/Artists/{id}", location!.ToString(),
            StringComparison.OrdinalIgnoreCase);

        // The header has to actually point at the resource, not merely exist.
        var followed = await client.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, followed.StatusCode);

        var fetched = await followed.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(id, fetched.GetProperty("id").GetInt32());
        Assert.Equal(
            "Location Header Test",
            fetched.GetProperty("name").GetString());
    }

    [Fact]
    public async Task An_unknown_artist_is_a_404()
    {
        var response = await _factory.CreateClient()
            .GetAsync("/api/artists/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Without this endpoint a client has no way to discover the ids that
    // POST /tracks/{id}/distribute expects.
    [Fact]
    public async Task The_dsp_list_returns_the_ids_distribute_expects()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var dsps = await client.GetFromJsonAsync<JsonElement>("/api/dsps");

        Assert.True(dsps.GetArrayLength() > 0);

        var firstId = dsps.EnumerateArray().First()
            .GetProperty("id").GetInt32();

        var drafts = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?status=Draft&pageSize=100");

        var draftId = drafts.GetProperty("items")
            .EnumerateArray()
            .First()
            .GetProperty("id")
            .GetInt32();

        var response = await client.PostAsJsonAsync(
            $"/api/tracks/{draftId}/distribute",
            new { dspIds = new[] { firstId } });

        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Every_dsp_has_a_name()
    {
        var dsps = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>("/api/dsps");

        Assert.All(
            dsps.EnumerateArray(),
            dsp => Assert.False(
                string.IsNullOrWhiteSpace(
                    dsp.GetProperty("name").GetString())));
    }
}
