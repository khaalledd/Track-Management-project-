using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.DTOs.Tracks;

public class CreateTrackRequest
{
    public string Title { get; set; } = string.Empty;

    public int ArtistId { get; set; }

    public string Isrc { get; set; } = string.Empty;

    public DateTime ReleaseDate { get; set; }

    public string Genre { get; set; } = string.Empty;
}