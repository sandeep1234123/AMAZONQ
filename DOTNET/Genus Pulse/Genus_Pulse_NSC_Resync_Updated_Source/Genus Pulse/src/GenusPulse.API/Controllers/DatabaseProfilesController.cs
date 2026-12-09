using GenusPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/database-profiles")]
[AllowAnonymous]
public sealed class DatabaseProfilesController(DatabaseProfileCatalog profileCatalog) : ControllerBase
{
    [HttpGet]
    public IActionResult GetProfiles() =>
        Ok(new DatabaseProfilesResponse(
            profileCatalog.GetProfiles(),
            profileCatalog.GetDefaultProfileId()));
}

public sealed record DatabaseProfilesResponse(
    IReadOnlyList<DatabaseProfileOption> Profiles,
    string? DefaultProfileId);
