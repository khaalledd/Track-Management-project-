using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MusicDistribution.Application.Common;
using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Application.Services;
using MusicDistribution.Domain.Enums;

namespace MusicDistribution.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TracksController : ControllerBase
{
    private readonly ITrackService _trackService;

    public TracksController(
        ITrackService trackService)
    {
        _trackService = trackService;
    }

    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<TrackResponse>> Create(
        CreateTrackRequest request)
    {
        var track = await _trackService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = track.Id },
            track);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TrackListItemResponse>>> GetAll(
        [FromQuery] int? artistId,
        [FromQuery] string? genre,
        [FromQuery] TrackStatus? status,
        [FromQuery] PaginationQuery? pagination = null)
    {
        var tracks = await _trackService.GetAllAsync(
            artistId,
            genre,
            status,
            pagination ?? new PaginationQuery());

        return Ok(tracks);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TrackResponse>> GetById(
        int id)
    {
        var track = await _trackService.GetByIdAsync(id);

        // Thrown rather than returned so this 404 goes through the same
        // middleware as every other one and comes back as problem+json with a
        // traceId. Returning an ad-hoc object here gave callers two different
        // error shapes for the same status code.
        if (track == null)
        {
            throw new KeyNotFoundException(
                $"Track with id {id} was not found.");
        }

        return Ok(track);
    }

    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TrackResponse>> UpdateStatus(
        int id,
        UpdateTrackStatusRequest request)
    {
        var track = await _trackService.UpdateStatusAsync(
            id,
            request);

        return Ok(track);
    }

    [Authorize(Policy = AuthorizationPolicies.RequireAdmin)]
    [HttpPost("{id:int}/distribute")]
    public async Task<ActionResult<TrackResponse>> Distribute(
        int id,
        DistributeTrackRequest request)
    {
        var track = await _trackService.DistributeAsync(
            id,
            request);

        return Ok(track);
    }
}
