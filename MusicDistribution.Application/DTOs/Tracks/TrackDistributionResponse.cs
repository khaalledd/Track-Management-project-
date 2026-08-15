using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.DTOs.Tracks;

public class TrackDistributionResponse
{
    public int DspId { get; set; }

    public string DspName { get; set; } = string.Empty;

    public DateTime SubmittedAt { get; set; }

    public DistributionStatus Status { get; set; }
}
