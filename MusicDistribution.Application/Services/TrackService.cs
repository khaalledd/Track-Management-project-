using MusicDistribution.Application.Common;
using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;
using MusicDistribution.Domain.Exceptions;

namespace MusicDistribution.Application.Services;

public class TrackService : ITrackService
{
    private readonly ITrackRepository _trackRepository;
    private readonly IArtistRepository _artistRepository;
    private readonly IDspRepository _dspRepository;

    public TrackService(
        ITrackRepository trackRepository,
        IArtistRepository artistRepository,
        IDspRepository dspRepository)
    {
        _trackRepository = trackRepository;
        _artistRepository = artistRepository;
        _dspRepository = dspRepository;
    }

    public async Task<TrackResponse> CreateAsync(
        CreateTrackRequest request)
    {
        // 1. Validate artist exists
        var artistExists = await _artistRepository.ExistsAsync(
            request.ArtistId);

        if (!artistExists)
        {
            throw new KeyNotFoundException(
                "Artist does not exist.");
        }

        // 2. Validate ISRC uniqueness
        var isrcExists = await _trackRepository.IsrcExistsAsync(
            request.Isrc);

        if (isrcExists)
        {
            throw new DomainException(
                "A track with this ISRC already exists.");
        }

        // 3. Create domain entity
        var track = new Track(
            request.Title,
            request.ArtistId,
            request.Isrc,
            request.ReleaseDate,
            request.Genre);

        // 4. Persist
        await _trackRepository.AddAsync(track);

        await _trackRepository.SaveChangesAsync();

        // 5. Re-read so the response carries the artist name. Building the DTO
        //    from the entity here would leave ArtistName blank, because the
        //    navigation property was never loaded on a track we just created.
        var created = await _trackRepository.GetByIdAsync(track.Id);

        return MapToResponse(created!);
    }

    public async Task<PagedResult<TrackListItemResponse>> GetAllAsync(
        int? artistId,
        string? genre,
        TrackStatus? status,
        PaginationQuery pagination)
    {
        return await _trackRepository.GetSummariesAsync(
            artistId,
            genre,
            status,
            pagination);
    }

    public async Task<TrackResponse?> GetByIdAsync(int id)
    {
        var track = await _trackRepository.GetByIdAsync(id);

        if (track == null)
        {
            return null;
        }

        return MapToResponse(track);
    }

    public async Task<TrackResponse> UpdateStatusAsync(
        int id,
        UpdateTrackStatusRequest request)
    {
        var track = await _trackRepository.GetByIdAsync(id);

        if (track == null)
        {
            throw new KeyNotFoundException(
                $"Track with id {id} was not found.");
        }

        track.UpdateStatus(request.Status);

        await _trackRepository.SaveChangesAsync();

        return MapToResponse(track);
    }

    public async Task<TrackResponse> DistributeAsync(
        int id,
        DistributeTrackRequest request)
    {
        var track = await _trackRepository.GetByIdAsync(id);

        if (track == null)
        {
            throw new KeyNotFoundException(
                $"Track with id {id} was not found.");
        }

        if (request.DspIds == null || request.DspIds.Count == 0)
        {
            throw new ArgumentException(
                "At least one DSP must be specified.");
        }

        var dspIds = request.DspIds
            .Distinct()
            .ToList();

        var dsps = await _dspRepository.GetByIdsAsync(dspIds);

        if (dsps.Count != dspIds.Count)
        {
            var foundIds = dsps
                .Select(d => d.Id)
                .ToHashSet();

            var missingIds = dspIds
                .Where(dspId => !foundIds.Contains(dspId))
                .ToList();

            throw new KeyNotFoundException(
                $"The following DSPs were not found: " +
                $"{string.Join(", ", missingIds)}");
        }

        foreach (var dspId in dspIds)
        {
            track.AddDistribution(dspId);
        }

        await _trackRepository.SaveChangesAsync();

        return MapToResponse(track);
    }

    private static TrackResponse MapToResponse(
        Track track)
    {
        return new TrackResponse
        {
            Id = track.Id,
            Title = track.Title,
            ArtistId = track.ArtistId,
            ArtistName = track.Artist.Name,
            Isrc = track.Isrc,
            ReleaseDate = track.ReleaseDate,
            Genre = track.Genre,
            Status = track.Status,

            Distributions = track.Distributions
                .Select(d => new TrackDistributionResponse
                {
                    DspId = d.DspId,
                    DspName = d.Dsp.Name,
                    SubmittedAt = d.SubmittedAt,
                    Status = d.Status
                })
                .ToList()
        };
    }
}
