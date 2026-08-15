using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace MusicDistribution.IntegrationTests;

public class TrackEndpointTests : IClassFixture<MusicDistributionApiFactory>
{
    private readonly MusicDistributionApiFactory _factory;

    public TrackEndpointTests(MusicDistributionApiFactory factory) =>
        _factory = factory;

    // Regression: the list mapped from an un-included navigation property, so
    // every track came back claiming no distributions while the detail
    // endpoint showed several.
    [Fact]
    public async Task The_list_reports_a_distribution_count_that_matches_the_detail()
    {
        var client = _factory.CreateClient();

        var page = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?pageSize=100");

        var listed = page.GetProperty("items")
            .EnumerateArray()
            .First(t => t.GetProperty("distributionCount").GetInt32() > 0);

        var id = listed.GetProperty("id").GetInt32();
        var countInList = listed.GetProperty("distributionCount").GetInt32();

        var detail = await client.GetFromJsonAsync<JsonElement>(
            $"/api/tracks/{id}");

        Assert.Equal(
            countInList,
            detail.GetProperty("distributions").GetArrayLength());
    }

    [Fact]
    public async Task The_seeded_catalogue_has_tracks_that_are_actually_distributed()
    {
        var page = await _factory.CreateClient()
            .GetFromJsonAsync<JsonElement>("/api/tracks?pageSize=100");

        var total = page.GetProperty("items")
            .EnumerateArray()
            .Sum(t => t.GetProperty("distributionCount").GetInt32());

        Assert.True(
            total > 0,
            "the seed data should include some deliveries, otherwise the " +
            "count assertion above proves nothing");
    }

    // Regression: distributing a draft used to 409, forcing a separate PATCH.
    [Fact]
    public async Task Distributing_a_draft_submits_it_in_the_same_call()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var drafts = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?status=Draft&pageSize=100");

        var draftId = drafts.GetProperty("items")
            .EnumerateArray()
            .First()
            .GetProperty("id")
            .GetInt32();

        var response = await client.PostAsJsonAsync(
            $"/api/tracks/{draftId}/distribute",
            new { dspIds = new[] { 1 } });

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("Submitted", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task The_same_dsp_twice_is_a_409_and_leaves_nothing_behind()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var drafts = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?status=Draft&pageSize=100");

        var draftId = drafts.GetProperty("items")
            .EnumerateArray()
            .Last()
            .GetProperty("id")
            .GetInt32();

        await client.PostAsJsonAsync(
            $"/api/tracks/{draftId}/distribute",
            new { dspIds = new[] { 2 } });

        var duplicate = await client.PostAsJsonAsync(
            $"/api/tracks/{draftId}/distribute",
            new { dspIds = new[] { 3, 2 } });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var detail = await client.GetFromJsonAsync<JsonElement>(
            $"/api/tracks/{draftId}");

        // DSP 3 from the rejected request must not have been persisted.
        Assert.Equal(1, detail.GetProperty("distributions").GetArrayLength());
    }

    // Every 404 has to look the same. A GET used to return an ad-hoc
    // { message } object while the write paths returned a problem document,
    // so a client had to parse two shapes for one status code.
    [Theory]
    [InlineData("/api/tracks/999999")]
    [InlineData("/api/artists/999999")]
    public async Task An_unknown_resource_is_a_404_carrying_a_problem_document(
        string route)
    {
        var response = await _factory.CreateClient().GetAsync(route);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("traceId", out _));
        Assert.Equal(404, body.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task A_business_rule_failure_returns_problem_json_with_a_trace_id()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var response = await client.PostAsJsonAsync(
            "/api/tracks/999999/distribute",
            new { dspIds = new[] { 1 } });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task The_genre_filter_ignores_case()
    {
        var client = _factory.CreateClient();

        var lower = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?genre=pop&pageSize=100");

        var upper = await client.GetFromJsonAsync<JsonElement>(
            "/api/tracks?genre=Pop&pageSize=100");

        Assert.Equal(
            lower.GetProperty("totalCount").GetInt32(),
            upper.GetProperty("totalCount").GetInt32());

        Assert.True(lower.GetProperty("totalCount").GetInt32() > 0);
    }

    [Fact]
    public async Task An_invalid_isrc_is_rejected_before_it_reaches_the_database()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var response = await client.PostAsJsonAsync(
            "/api/tracks",
            new
            {
                title = "Bad ISRC",
                artistId = 1,
                isrc = "nope",
                releaseDate = "2026-01-01",
                genre = "Pop"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
