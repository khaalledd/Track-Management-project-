using MusicDistribution.Application.Common;
using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Application.Interfaces;

public interface IArtistRepository
{
    Task AddAsync(Artist artist);

    Task<(List<Artist> Items, int TotalCount)> GetPageAsync(
        PaginationQuery pagination);

    Task<Artist?> GetByIdAsync(int id);

    Task<bool> ExistsAsync(int id);

    Task SaveChangesAsync();
}