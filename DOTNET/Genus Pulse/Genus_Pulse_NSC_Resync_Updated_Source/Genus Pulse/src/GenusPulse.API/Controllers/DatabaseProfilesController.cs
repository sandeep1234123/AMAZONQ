using GenusPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/database-profiles")]
[AllowAnonymous]
public sealed class DatabaseProfilesController(
    DatabaseProfileCatalog profileCatalog,
    DatabaseInitializer databaseInitializer) : ControllerBase
{
    [HttpGet]
    public IActionResult GetProfiles() =>
        Ok(new DatabaseProfilesResponse(
            profileCatalog.GetProfiles(),
            profileCatalog.GetDefaultProfileId()));

    [HttpPost("{profileId}/initialize")]
    public async Task<IActionResult> InitializeProfile(string profileId)
    {
        if (!profileCatalog.TryGetProfile(profileId, out _) ||
            !profileCatalog.TryGetConnectionString(profileId, "Default", out _))
        {
            return BadRequest(new { message = "Select a configured project environment." });
        }

        await databaseInitializer.InitializeAsync(profileId);
        return Ok(new { profileId, initialized = true });
    }
}

public sealed record DatabaseProfilesResponse(
    IReadOnlyList<DatabaseProfileOption> Profiles,
    string? DefaultProfileId);
