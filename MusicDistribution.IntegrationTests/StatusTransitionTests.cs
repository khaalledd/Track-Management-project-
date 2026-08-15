using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MusicDistribution.Domain.Enums;
using MusicDistribution.Infrastructure.Persistence;
using Xunit;

namespace MusicDistribution.IntegrationTests;

/// <summary>
/// Covers PATCH /api/tracks/{id}/status, and in particular the rule that a
/// track cannot claim to be distributed unless something actually went out.
/// </summary>
public class StatusTransitionTests
    : IClassFixture<MusicDistributionApiFactory>
{
    private readonly MusicDistributionApiFactory _factory;

    public StatusTransitionTests(MusicDistributionApiFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task Marking_a_track_distributed_with_no_deliveries_is_a_409()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateSubmittedTrackWithoutDistributionsAsync(client);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Distributed" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        // The refusal has to leave the track where it was.
        var track = await client.GetFromJsonAsync<JsonElement>(
            $"/api/tracks/{trackId}");

        Assert.Equal("Submitted", track.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Marking_a_track_distributed_when_every_delivery_was_rejected_is_a_409()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateSubmittedTrackWithDistributionAsync(
            client,
            DistributionStatus.Rejected);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Distributed" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData(DistributionStatus.Pending)]
    [InlineData(DistributionStatus.Live)]
    public async Task Marking_a_track_distributed_succeeds_once_something_is_out(
        DistributionStatus deliveryStatus)
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateSubmittedTrackWithDistributionAsync(
            client,
            deliveryStatus);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Distributed" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("Distributed", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task The_409_explains_the_rule_rather_than_leaking_internals()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateSubmittedTrackWithoutDistributionsAsync(client);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Distributed" });

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            "pending or live",
            body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task A_draft_still_cannot_skip_straight_to_distributed()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateDraftTrackAsync(client);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Distributed" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_track_cannot_be_moved_back_to_draft()
    {
        var client = await _factory.CreateClient().AuthenticateAsAdminAsync();

        var trackId = await CreateSubmittedTrackWithoutDistributionsAsync(client);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Draft" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // --- arrangement helpers -------------------------------------------------

    private static async Task<int> CreateDraftTrackAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/tracks",
            new
            {
                title = "Status Transition Fixture",
                artistId = 1,
                isrc = NewIsrc(),
                releaseDate = "2026-06-01",
                genre = "Pop"
            });

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("id").GetInt32();
    }

    /// <summary>
    /// Submitted with nothing sent anywhere. Reached by an explicit status
    /// change rather than by distributing, because distributing is what
    /// creates the delivery this fixture must not have.
    /// </summary>
    private static async Task<int> CreateSubmittedTrackWithoutDistributionsAsync(
        HttpClient client)
    {
        var trackId = await CreateDraftTrackAsync(client);

        var response = await client.PatchAsJsonAsync(
            $"/api/tracks/{trackId}/status",
            new { status = "Submitted" });

        response.EnsureSuccessStatusCode();

        return trackId;
    }

    /// <summary>
    /// Submitted with exactly one delivery in the requested state. Distributing
    /// through the API always produces a Pending row - there is no endpoint
    /// that reports a DSP's verdict back - so anything else is set directly on
    /// the database, which is what a real DSP callback would eventually do.
    /// </summary>
    private async Task<int> CreateSubmittedTrackWithDistributionAsync(
        HttpClient client,
        DistributionStatus deliveryStatus)
    {
        var trackId = await CreateDraftTrackAsync(client);

        var distribute = await client.PostAsJsonAsync(
            $"/api/tracks/{trackId}/distribute",
            new { dspIds = new[] { 1 } });

        distribute.EnsureSuccessStatusCode();

        if (deliveryStatus == DistributionStatus.Pending)
        {
            return trackId;
        }

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var delivery = await context.TrackDistributions
            .SingleAsync(d => d.TrackId == trackId);

        if (deliveryStatus == DistributionStatus.Live)
        {
            delivery.MarkLive();
        }
        else
        {
            delivery.Reject();
        }

        await context.SaveChangesAsync();

        return trackId;
    }

    /// <summary>
    /// A unique, well-formed ISRC. The tests in this class share one database,
    /// and the ISRC column is uniquely indexed.
    /// </summary>
    private static string NewIsrc()
    {
        var suffix = new string(
            Guid.NewGuid().ToString("N").ToUpperInvariant()
                .Where(char.IsAsciiLetterOrDigit)
                .Take(7)
                .ToArray());

        return $"GBTST{suffix}";
    }
}
