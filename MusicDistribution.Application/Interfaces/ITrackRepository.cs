using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.Interfaces;

public interface ITrackRepository
{
    Task AddAsync(Track track);

    Task<Track?> GetByIdAsync(int id);

    Task<List<Track>> GetAllAsync(
        int? artistId,
        string? genre,
        TrackStatus? status);

    Task<bool> IsrcExistsAsync(string isrc);

    Task<bool> ExistsAsync(int id);

    Task SaveChangesAsync();
}