using MusicDistribution.Application.DTOs.Dsps;
using MusicDistribution.Application.Interfaces;

namespace MusicDistribution.Application.Services;

public class DspService : IDspService
{
    private readonly IDspRepository _dspRepository;

    public DspService(IDspRepository dspRepository)
    {
        _dspRepository = dspRepository;
    }

    public async Task<List<DspResponse>> GetAllAsync()
    {
        var dsps = await _dspRepository.GetAllAsync();

        return dsps
            .Select(d => new DspResponse
            {
                Id = d.Id,
                Name = d.Name
            })
            .ToList();
    }
}
