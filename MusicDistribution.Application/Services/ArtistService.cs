using MusicDistribution.Application.Common;
using MusicDistribution.Application.DTOs.Artists;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Application.Services;

public class ArtistService : IArtistService
{
    private readonly IArtistRepository _artistRepository;

    public ArtistService(
        IArtistRepository artistRepository)
    {
        _artistRepository = artistRepository;
    }

    public async Task<ArtistResponse> CreateAsync(
        CreateArtistRequest request)
    {
        var artist = new Artist(
            request.Name,
            request.Email,
            request.Country);

        await _artistRepository.AddAsync(artist);

        await _artistRepository.SaveChangesAsync();

        return new ArtistResponse
        {
            Id = artist.Id,
            Name = artist.Name,
            Email = artist.Email,
            Country = artist.Country
        };
    }

    public async Task<PagedResult<ArtistResponse>> GetAllAsync(
        PaginationQuery pagination)
    {
        var (artists, totalCount) =
            await _artistRepository.GetPageAsync(pagination);

        return new PagedResult<ArtistResponse>
        {
            Items = artists.Select(MapToResponse).ToList(),
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ArtistResponse?> GetByIdAsync(int id)
    {
        var artist = await _artistRepository.GetByIdAsync(id);

        return artist == null
            ? null
            : MapToResponse(artist);
    }

    private static ArtistResponse MapToResponse(Artist artist) =>
        new ArtistResponse
        {
            Id = artist.Id,
            Name = artist.Name,
            Email = artist.Email,
            Country = artist.Country
        };
}
