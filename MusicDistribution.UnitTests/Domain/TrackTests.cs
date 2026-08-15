using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;
using MusicDistribution.Domain.Exceptions;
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

    /// <summary>
    /// A distributed track, reached the only way there is: send it somewhere,
    /// then say so. There is no setter that skips the delivery.
    /// </summary>
    private static Track Distributed()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);
        track.UpdateStatus(TrackStatus.Distributed);

        return track;
    }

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

        Assert.Throws<DomainException>(() => track.Submit());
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
        var track = Distributed();

        track.AddDistribution(dspId: 2);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Fact]
    public void The_same_dsp_cannot_be_added_twice()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);

        var exception = Assert.Throws<DomainException>(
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

        Assert.Throws<DomainException>(
            () => track.UpdateStatus(TrackStatus.Draft));
    }

    [Fact]
    public void A_draft_cannot_skip_straight_to_distributed()
    {
        var track = NewTrack();

        Assert.Throws<DomainException>(
            () => track.UpdateStatus(TrackStatus.Distributed));
    }

    [Fact]
    public void A_distributed_track_cannot_go_back_to_submitted()
    {
        var track = Distributed();

        Assert.Throws<DomainException>(
            () => track.UpdateStatus(TrackStatus.Submitted));
    }

    [Fact]
    public void Re_applying_the_current_status_is_allowed_so_patch_stays_idempotent()
    {
        var track = Distributed();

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
            // A delivery has to exist before the track can claim to be
            // distributed; this used to be reachable with none.
            track.AddDistribution(dspId: 1);
            track.UpdateStatus(TrackStatus.Distributed);
        }

        Assert.Equal(target, track.Status);
    }

    // "Distributed" asserts the track reached a DSP. These four cases are the
    // whole rule: nothing sent, everything refused, or something in flight.
    [Fact]
    public void A_submitted_track_with_no_deliveries_cannot_be_marked_distributed()
    {
        var track = NewTrack();
        track.UpdateStatus(TrackStatus.Submitted);

        var exception = Assert.Throws<DomainException>(
            () => track.UpdateStatus(TrackStatus.Distributed));

        Assert.Contains("pending or live", exception.Message);
        Assert.Equal(TrackStatus.Submitted, track.Status);
    }

    [Fact]
    public void A_track_whose_only_delivery_was_rejected_cannot_be_marked_distributed()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);
        track.Distributions.Single().Reject();

        var exception = Assert.Throws<DomainException>(
            () => track.UpdateStatus(TrackStatus.Distributed));

        Assert.Contains("pending or live", exception.Message);
        Assert.Equal(TrackStatus.Submitted, track.Status);
    }

    [Fact]
    public void A_pending_delivery_is_enough_to_be_marked_distributed()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);

        track.UpdateStatus(TrackStatus.Distributed);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Fact]
    public void A_live_delivery_is_enough_to_be_marked_distributed()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);
        track.Distributions.Single().MarkLive();

        track.UpdateStatus(TrackStatus.Distributed);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Fact]
    public void One_surviving_delivery_among_rejected_ones_is_enough()
    {
        var track = NewTrack();
        track.AddDistribution(dspId: 1);
        track.AddDistribution(dspId: 2);

        track.Distributions.First().Reject();

        track.UpdateStatus(TrackStatus.Distributed);

        Assert.Equal(TrackStatus.Distributed, track.Status);
    }

    [Fact]
    public void The_distributions_collection_cannot_be_modified_from_outside()
    {
        var track = NewTrack();

        Assert.IsNotType<List<TrackDistribution>>(track.Distributions);
    }
}
