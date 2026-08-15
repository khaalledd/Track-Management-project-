using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.DTOs.Tracks;

public class UpdateTrackStatusRequest
{
    public TrackStatus Status { get; set; }
}