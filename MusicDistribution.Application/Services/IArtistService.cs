using MusicDistribution.Application.Common;
using MusicDistribution.Application.DTOs.Artists;

namespace MusicDistribution.Application.Services;

public interface IArtistService
{
    Task<ArtistResponse> CreateAsync(
        CreateArtistRequest request);

    Task<PagedResult<ArtistResponse>> GetAllAsync(
        PaginationQuery pagination);

    Task<ArtistResponse?> GetByIdAsync(int id);
}
