using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApexRacers.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
public class AdminController(AdminService admin, AccountDeletionService accountDeletion,
    FieldExclusionService fieldExclusions) : ControllerBase
{
    // ── Users ─────────────────────────────────────────────────────────────────

    [ProducesResponseType<IReadOnlyList<AdminUserDto>>(StatusCodes.Status200OK)]
    [HttpGet("users")]
    public async Task<IActionResult> GetUsersAsync(CancellationToken ct) =>
        Ok(await admin.GetUsersAsync(ct));

    [ProducesResponseType<AdminUserDto>(StatusCodes.Status200OK)]
    [HttpPut("users/{userId:guid}/role")]
    public async Task<IActionResult> SetUserRoleAsync(Guid userId, [FromBody] AdminUpdateUserRoleRequest request, CancellationToken ct) =>
        Ok(await admin.SetUserRoleAsync(userId, request.Role, ct));

    // ── Account deletion (#635) ───────────────────────────────────────────────

    /// <summary>
    /// Starts an account deletion for a User who asked by email from the account's address,
    /// recording the calling Admin and the reason. From there it is a self-service request: seven
    /// days of Pending Deletion, and the User is emailed the cancel link. For an account already
    /// pending it changes nothing and says so.
    /// </summary>
    [ProducesResponseType<AdminAccountDeletionStartedDto>(StatusCodes.Status200OK)]
    [HttpPost("users/{userId:guid}/deletion")]
    public async Task<IActionResult> RequestUserDeletionAsync(
        Guid userId, [FromBody] AdminRequestAccountDeletionRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var adminId))
            return Unauthorized();

        return Ok(await accountDeletion.RequestByAdminAsync(userId, adminId, request.Reason, ct));
    }

    /// <summary>Every account in Pending Deletion, soonest due first.</summary>
    [ProducesResponseType<IReadOnlyList<AdminPendingDeletionDto>>(StatusCodes.Status200OK)]
    [HttpGet("pending-deletions")]
    public async Task<IActionResult> GetPendingDeletionsAsync(CancellationToken ct) =>
        Ok(await accountDeletion.ListPendingAsync(ct));

    // ── Field Exclusion (#636) ────────────────────────────────────────────────

    /// <summary>
    /// Applies a Field Exclusion for a Driver who asked by email, recording the calling Admin, the
    /// request date and a note. From the next read the Driver is left out of every Field. For a
    /// Driver already excluded it changes nothing and says so.
    /// </summary>
    [ProducesResponseType<AdminFieldExclusionAppliedDto>(StatusCodes.Status200OK)]
    [HttpPost("field-exclusions")]
    public async Task<IActionResult> ApplyFieldExclusionAsync(
        [FromBody] AdminApplyFieldExclusionRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var adminId))
            return Unauthorized();

        return Ok(await fieldExclusions.ApplyAsync(adminId, request, ct));
    }

    /// <summary>Every active Field Exclusion, most recently applied first.</summary>
    [ProducesResponseType<IReadOnlyList<AdminFieldExclusionDto>>(StatusCodes.Status200OK)]
    [HttpGet("field-exclusions")]
    public async Task<IActionResult> GetFieldExclusionsAsync(CancellationToken ct) =>
        Ok(await fieldExclusions.ListAsync(ct));

    // ── Feature flags ─────────────────────────────────────────────────────────

    [ProducesResponseType<List<FeatureFlagDto>>(StatusCodes.Status200OK)]
    [HttpGet("feature-flags")]
    public async Task<IActionResult> GetFlagsAsync(CancellationToken ct) =>
        Ok(await admin.GetAllFlagsAsync(ct));

    [ProducesResponseType<FeatureFlagDto>(StatusCodes.Status200OK)]
    [HttpPost("feature-flags")]
    public async Task<IActionResult> CreateFlagAsync([FromBody] CreateFeatureFlagRequest request, CancellationToken ct) =>
        Ok(await admin.CreateFlagAsync(request, ct));

    [ProducesResponseType<FeatureFlagDto>(StatusCodes.Status200OK)]
    [HttpPut("feature-flags/{id:int}")]
    public async Task<IActionResult> UpdateFlagAsync(int id, [FromBody] UpdateFeatureFlagRequest request, CancellationToken ct) =>
        Ok(await admin.UpdateFlagAsync(id, request, ct));

    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [HttpDelete("feature-flags/{id:int}")]
    public async Task<IActionResult> DeleteFlagAsync(int id, CancellationToken ct)
    {
        try
        {
            await admin.DeleteFlagAsync(id, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
