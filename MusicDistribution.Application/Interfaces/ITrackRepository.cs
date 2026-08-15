using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.Interfaces;

public interface ITrackRepository
{
    Task AddAsync(Track track);

    Task<Track?> GetByIdAsync(int id);

    /// <summary>
    /// Read model for the list view. This returns a projection rather than
    /// entities on purpose - the list needs a per-track distribution count,
    /// and loading the distribution rows to count them in memory would pull
    /// the whole delivery table across for a page of results.
    /// </summary>
    Task<List<TrackListItemResponse>> GetSummariesAsync(
        int? artistId,
        string? genre,
        TrackStatus? status);

    Task<bool> IsrcExistsAsync(string isrc);

    Task<bool> ExistsAsync(int id);

    Task SaveChangesAsync();
}