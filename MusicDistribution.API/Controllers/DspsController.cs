using Microsoft.AspNetCore.Mvc;
using MusicDistribution.Application.DTOs.Dsps;
using MusicDistribution.Application.Services;

namespace MusicDistribution.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DspsController : ControllerBase
{
    private readonly IDspService _dspService;

    public DspsController(
        IDspService dspService)
    {
        _dspService = dspService;
    }

    /// <summary>
    /// The DSPs a track can be sent to. Anonymous like the other reads: a
    /// client has to be able to render the list of delivery targets before
    /// anyone signs in, and the ids here are what POST /tracks/{id}/distribute
    /// expects.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<DspResponse>>> GetAll()
    {
        var dsps = await _dspService.GetAllAsync();

        return Ok(dsps);
    }
}
