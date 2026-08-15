using MusicDistribution.Application.DTOs.Dsps;

namespace MusicDistribution.Application.Services;

public interface IDspService
{
    Task<List<DspResponse>> GetAllAsync();
}
