using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Application.Interfaces;

public interface IDspRepository
{
    Task<List<Dsp>> GetAllAsync();

    Task<List<Dsp>> GetByIdsAsync(List<int> ids);

    Task<bool> ExistsAsync(int id);
}