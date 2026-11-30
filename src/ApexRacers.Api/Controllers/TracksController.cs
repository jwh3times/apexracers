using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ApexRacers.Api.Controllers;

// Public — the track catalog is non-sensitive reference data. When a valid token is present the
// "your best laps" overlay on detail is populated for that user; otherwise it is omitted.
[ApiController]
[Route("api/tracks")]
public class TracksController(TrackCatalogService catalog) : ControllerBase
{
    [ProducesResponseType<IReadOnlyList<TrackCatalogItemDto>>(StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken ct) =>
        Ok(await catalog.ListAsync(ct));

    [ProducesResponseType<TrackCatalogDetailDto>(StatusCodes.Status200OK)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAsync(int id, CancellationToken ct)
    {
        Guid? userId = Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var uid)
            ? uid
            : null;

        return Ok(await catalog.GetAsync(id, userId, ct));
    }
}
