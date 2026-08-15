using Microsoft.EntityFrameworkCore;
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

    public async Task<List<TrackListItemResponse>> GetSummariesAsync(
        int? artistId,
        string? genre,
        TrackStatus? status)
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

        // Projecting straight to the response means the distribution count
        // is a COUNT in SQL, and no Include is needed for the artist name.
        return await query
            .OrderBy(t => t.Title)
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