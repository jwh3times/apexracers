using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApexRacers.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexRacers.Api.Controllers;

[ApiController]
[Route("api/subsessions")]
public class SubsessionController(
    SubsessionDetailService detail,
    LapDataService lapData,
    SubjectDriverContext subjectDriverContext) : ControllerBase
{
    // Public — official race results, mirroring WeekController. Unknown ids surface as a
    // 404 via the KeyNotFoundException mapping in ExceptionHandlingMiddleware.
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAsync(int id, CancellationToken ct) =>
        Ok(await detail.GetAsync(id, ct));

    // The Subject Driver's lap trace. No caller-supplied Customer ID selects another Driver (#590, ADR 0006).
    [HttpGet("{id:int}/laps")]
    [Authorize]
    public async Task<IActionResult> GetLapsAsync(int id, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(userIdStr, out var userId))
            return Unauthorized();
        var subjectDriverCustId = await subjectDriverContext
            .GetRequiredSubjectDriverCustIdAsync(userId, ct);

        return Ok(await lapData.GetDriverLapsAsync(id, subjectDriverCustId, ct));
    }
}
