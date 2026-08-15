using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicDistribution.Application.Common;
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

        // Points at GetById, not GetAll: GetAll takes no id, so the Location
        // header used to come back as a query string on the collection rather
        // than the URL of the artist that was just created.
        return CreatedAtAction(
            nameof(GetById),
            new { id = artist.Id },
            artist);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ArtistResponse>>> GetAll(
        [FromQuery] PaginationQuery? pagination = null)
    {
        var artists = await _artistService.GetAllAsync(
            pagination ?? new PaginationQuery());

        return Ok(artists);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ArtistResponse>> GetById(int id)
    {
        var artist = await _artistService.GetByIdAsync(id);

        if (artist == null)
        {
            return NotFound(new
            {
                message = $"Artist with id {id} was not found."
            });
        }

        return Ok(artist);
    }
}
