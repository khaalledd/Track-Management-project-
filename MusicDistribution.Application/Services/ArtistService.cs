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

    public async Task<List<ArtistResponse>> GetAllAsync()
    {
        var artists = await _artistRepository.GetAllAsync();

        return artists.Select(a => new ArtistResponse
        {
            Id = a.Id,
            Name = a.Name,
            Email = a.Email,
            Country = a.Country
        }).ToList();
    }
}
