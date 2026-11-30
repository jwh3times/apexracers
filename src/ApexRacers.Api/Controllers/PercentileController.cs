using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApexRacers.Api.Services;
using ApexRacers.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexRacers.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/series/{seriesId}/weeks/{raceWeekIndex}/cars/{carId}/percentile")]
public class PercentileController(
    PercentileCalculationService percentile,
    SubjectDriverContext subjectDriverContext) : ControllerBase
{
    // Always the caller's Subject Driver: no caller-supplied Customer ID selects another Driver (#590, ADR 0006).
    [HttpGet]
    public async Task<IActionResult> GetPercentileAsync(
        int seriesId,
        int raceWeekIndex,
        int carId,
        [FromQuery] bool includeUploadedLaps = false,
        [FromQuery] List<LapSessionType>? uploadedLapTypes = null,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();

        var subjectDriverCustId = await subjectDriverContext
            .GetRequiredSubjectDriverCustIdAsync(userId, ct);
        var evidence = PersonalBestEvidence.FromRequest(includeUploadedLaps, uploadedLapTypes);
        var result = await percentile.ComputeAndCacheAsync(
            seriesId, raceWeekIndex, carId, subjectDriverCustId, evidence, userId, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
