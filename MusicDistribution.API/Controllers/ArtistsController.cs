using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicDistribution.Application.DTOs.Artists;
using MusicDistribution.Application.Services;

namespace MusicDistribution.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArtistsController : ControllerBase
{
    private readonly IArtistService _artistService;

    public ArtistsController(
        IArtistService artistService)
    {
        _artistService = artistService;
    }

    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<ArtistResponse>> Create(
        CreateArtistRequest request)
    {
        var artist = await _artistService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetAll),
            new { id = artist.Id },
            artist);
    }

    [HttpGet]
    public async Task<ActionResult<List<ArtistResponse>>> GetAll()
    {
        var artists = await _artistService.GetAllAsync();

        return Ok(artists);
    }
}
