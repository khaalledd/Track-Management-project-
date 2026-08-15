using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Domain.Enums;

namespace MusicDistribution.Application.Services;

public interface ITrackService
{
    Task<TrackResponse> CreateAsync(
        CreateTrackRequest request);

    Task<List<TrackListItemResponse>> GetAllAsync(
        int? artistId,
        string? genre,
        TrackStatus? status);

    Task<TrackResponse?> GetByIdAsync(int id);

    Task<TrackResponse> UpdateStatusAsync(
        int id,
        UpdateTrackStatusRequest request);

    Task<TrackResponse> DistributeAsync(
        int id,
        DistributeTrackRequest request);
}
