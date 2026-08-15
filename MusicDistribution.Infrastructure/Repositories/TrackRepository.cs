using Microsoft.EntityFrameworkCore;
using MusicDistribution.Application.Common;
using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;
using MusicDistribution.Infrastructure.Persistence;

namespace MusicDistribution.Infrastructure.Repositories;

public class TrackRepository : ITrackRepository
{
    private readonly AppDbContext _context;

    public TrackRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Track track)
    {
        await _context.Tracks.AddAsync(track);
    }

    public async Task<Track?> GetByIdAsync(int id)
    {
        return await _context.Tracks
            .Include(t => t.Artist)
            .Include(t => t.Distributions)
                .ThenInclude(td => td.Dsp)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<PagedResult<TrackListItemResponse>> GetSummariesAsync(
        int? artistId,
        string? genre,
        TrackStatus? status,
        PaginationQuery pagination)
    {
        IQueryable<Track> query = _context.Tracks
            .AsNoTracking();

        if (artistId.HasValue)
        {
            query = query.Where(t =>
                t.ArtistId == artistId.Value);
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            // SQLite compares TEXT case-sensitively by default, where SQL
            // Server's default collation does not. Without this, ?genre=pop
            // silently stops matching "Pop" - the filter returns an empty
            // list rather than an error, which is the worst way to fail.
            var normalisedGenre = genre.Trim().ToLower();

            query = query.Where(t =>
                t.Genre.ToLower() == normalisedGenre);
        }

        if (status.HasValue)
        {
            query = query.Where(t =>
                t.Status == status.Value);
        }

        // Counted before paging so TotalCount reflects the filter rather than
        // the page, and counted on the filtered query so it stays a COUNT in
        // SQL instead of materialising the rows.
        var totalCount = await query.CountAsync();

        // Ordering by title alone is not a total order - two tracks can share
        // one - and a non-deterministic order makes rows shift between pages.
        // Id breaks the tie.
        var items = await query
            .OrderBy(t => t.Title)
            .ThenBy(t => t.Id)
            .Skip(pagination.Skip)
            .Take(pagination.PageSize)
            .Select(t => new TrackListItemResponse
            {
                Id = t.Id,
                Title = t.Title,
                ArtistId = t.ArtistId,
                ArtistName = t.Artist.Name,
                Isrc = t.Isrc,
                ReleaseDate = t.ReleaseDate,
                Genre = t.Genre,
                Status = t.Status,
                DistributionCount = t.Distributions.Count
            })
            .ToListAsync();

        return new PagedResult<TrackListItemResponse>
        {
            Items = items,
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> IsrcExistsAsync(string isrc)
    {
        return await _context.Tracks
            .AnyAsync(t => t.Isrc == isrc);
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Tracks
            .AnyAsync(t => t.Id == id);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}