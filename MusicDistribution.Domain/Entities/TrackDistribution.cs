using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Domain.Entities;

public class TrackDistribution
{
    public int Id { get; private set; }

    public int TrackId { get; private set; }

    public Track Track { get; private set; } = null!;

    public int DspId { get; private set; }

    public Dsp Dsp { get; private set; } = null!;

    public DateTime SubmittedAt { get; private set; }

    public DistributionStatus Status { get; private set; }

    private TrackDistribution()
    {
    }

    public TrackDistribution(
        int trackId,
        int dspId)
    {
        TrackId = trackId;
        DspId = dspId;
        SubmittedAt = DateTime.UtcNow;
        Status = DistributionStatus.Pending;
    }

    public void MarkLive()
    {
        Status = DistributionStatus.Live;
    }

    public void Reject()
    {
        Status = DistributionStatus.Rejected;
    }
}