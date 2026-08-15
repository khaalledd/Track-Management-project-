using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.DTOs.Tracks;

/// <summary>
/// The shape returned by the track list. It deliberately carries a count
/// rather than the distribution rows themselves: a list of 200 tracks would
/// otherwise drag every DSP row along with it, and the list view only needs
/// to know whether a track has been delivered anywhere.
/// Use <see cref="TrackResponse"/> when the caller asks for a single track.
/// </summary>
public class TrackListItemResponse
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int ArtistId { get; set; }

    public string ArtistName { get; set; } = string.Empty;

    public string Isrc { get; set; } = string.Empty;

    public DateTime ReleaseDate { get; set; }

    public string Genre { get; set; } = string.Empty;

    public TrackStatus Status { get; set; }

    public int DistributionCount { get; set; }
}
