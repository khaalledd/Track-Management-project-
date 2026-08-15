using Microsoft.EntityFrameworkCore;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Infrastructure.Persistence;

namespace MusicDistribution.Infrastructure.Repositories;

public class DspRepository : IDspRepository
{
    private readonly AppDbContext _context;

    public DspRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Dsp>> GetAllAsync()
    {
        return await _context.Dsps
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<List<Dsp>> GetByIdsAsync(List<int> ids)
    {
        return await _context.Dsps
            .Where(d => ids.Contains(d.Id))
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _context.Dsps
            .AnyAsync(d => d.Id == id);
    }
}