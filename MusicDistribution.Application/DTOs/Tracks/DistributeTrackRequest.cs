namespace MusicDistribution.Application.DTOs.Tracks;

public class DistributeTrackRequest
{
    public List<int> DspIds { get; set; } = new();
}