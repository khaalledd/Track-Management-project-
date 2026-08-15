using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;
using Xunit;

namespace MusicDistribution.UnitTests.Domain;

public class TrackTests
{
    private static Track NewTrack() =>
        new Track(
            "Neon Dreams",
            artistId: 1,
            "USABC1234501",
            new DateTime(2026, 5, 10),
            "Synthwave");

    [Fact]
    public void A_new_track_starts_as_a_draft()
    {
        Assert.Equal(TrackStatus.Draft, NewTrack().Status);
    }

    [Fact]
    public void Submitting_a_draft_moves_it_to_submitted()
    {
        var track = NewTrack();

        track.Submit();

        Assert.Equal(TrackStatus.Submitted, track.Status);
    }

    [Fact]
    public void Submitting_a_track_twice_is_rejected()
    {
        var track = NewTrack();
        track.Submit();

        Assert.Throws<InvalidOperationException>(() => track.Submit());
    }

    [Fact]
    public void Only_a_submitted_track_can_be_marked_distributed()
    {
        var draft = NewTrack();

        Assert.Throws<InvalidOperationException>(
            () => draft.MarkAsDistributed());
    }

    // Regression: distributing a draft used to throw, forcing the caller to
    // PATCH the status first. Sending a track to a DSP is what submitting it
    // means, so the transition happens as part of the same call.
    [Fact]
    public void Distributing_a_draft_submits_it()
    {
        var track = NewTrack();

        track.AddDistribution(dspId: 1);

        Assert.Equal(TrackStatus.Submitted, track.Status);
        Assert.Single(track.Distributions);
    }

    [Fact]
    public void Distributing_an_already_submitted_track_leaves_the_status_alone()
    {
        var track = NewTrack();
        track.Submit();

        track.AddDistribution(dspId: 1);

        Assert.Equal(TrackStatus.Submitted, track.Status);
    }

    [Fact]
    public void A_distributed_track_stays_distributed_when_sent_to_another_dsp()
    {
        var track = NewTrack();
        track.Submit();
        track.MarkAsDistributed();

        track.AddDistribution(dspId: 1);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Fact]
    public void The_same_dsp_cannot_be_added_twice()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);

        var exception = Assert.Throws<InvalidOperationException>(
            () => track.AddDistribution(dspId: 1));

        Assert.Contains("already distributed", exception.Message);
        Assert.Single(track.Distributions);
    }

    [Fact]
    public void A_new_distribution_starts_pending()
    {
        var track = NewTrack();

        track.AddDistribution(dspId: 1);

        Assert.Equal(
            DistributionStatus.Pending,
            track.Distributions.Single().Status);
    }

    [Fact]
    public void A_track_cannot_be_moved_back_to_draft()
    {
        var track = NewTrack();
        track.Submit();

        Assert.Throws<InvalidOperationException>(
            () => track.UpdateStatus(TrackStatus.Draft));
    }

    [Fact]
    public void A_draft_cannot_skip_straight_to_distributed()
    {
        var track = NewTrack();

        Assert.Throws<InvalidOperationException>(
            () => track.UpdateStatus(TrackStatus.Distributed));
    }

    [Fact]
    public void A_distributed_track_cannot_go_back_to_submitted()
    {
        var track = NewTrack();
        track.Submit();
        track.MarkAsDistributed();

        Assert.Throws<InvalidOperationException>(
            () => track.UpdateStatus(TrackStatus.Submitted));
    }

    [Fact]
    public void Re_applying_the_current_status_is_allowed_so_patch_stays_idempotent()
    {
        var track = NewTrack();
        track.Submit();
        track.MarkAsDistributed();

        track.UpdateStatus(TrackStatus.Distributed);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Theory]
    [InlineData(TrackStatus.Submitted)]
    [InlineData(TrackStatus.Distributed)]
    public void The_lifecycle_runs_draft_to_submitted_to_distributed(
        TrackStatus target)
    {
        var track = NewTrack();

        track.UpdateStatus(TrackStatus.Submitted);

        if (target == TrackStatus.Distributed)
        {
            track.UpdateStatus(TrackStatus.Distributed);
        }

        Assert.Equal(target, track.Status);
    }

    [Fact]
    public void The_distributions_collection_cannot_be_modified_from_outside()
    {
        var track = NewTrack();

        Assert.IsNotType<List<TrackDistribution>>(track.Distributions);
    }
}
