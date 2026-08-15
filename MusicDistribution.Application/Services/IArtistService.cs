using MusicDistribution.Application.DTOs.Artists;

namespace MusicDistribution.Application.Services;

public interface IArtistService
{
    Task<ArtistResponse> CreateAsync(
        CreateArtistRequest request);

    Task<List<ArtistResponse>> GetAllAsync();
}
