using Microsoft.EntityFrameworkCore;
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

    public async Task<List<Track>> GetAllAsync(
        int? artistId,
        string? genre,
        TrackStatus? status)
    {
        IQueryable<Track> query = _context.Tracks
            .AsNoTracking()
            .Include(t => t.Artist);

        if (artistId.HasValue)
        {
            query = query.Where(t =>
                t.ArtistId == artistId.Value);
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            query = query.Where(t =>
                t.Genre == genre);
        }

        if (status.HasValue)
        {
            query = query.Where(t =>
                t.Status == status.Value);
        }

        return await query
            .OrderBy(t => t.Title)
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