using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.MeterInstallation.DTOs;
using GenusPulse.SharedKernel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/assetpulse")]
[Authorize]
public class MeterTrackerController(IMeterInstallationRepository repository) : ControllerBase
{
    [HttpGet("dashboard-overview")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetDashboardOverview()
    {
        var result = await repository.GetTrackerDashboardOverviewAsync();
        return Ok(ApiResponse<IEnumerable<MeterTrackerStatusCountDto>>.Ok(result));
    }

    [HttpGet("installation-type-counts")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetInstallationTypeCounts()
    {
        var result = await repository.GetTrackerInstallationTypeCountsAsync();
        return Ok(ApiResponse<IEnumerable<MeterTrackerInstallationTypeCountDto>>.Ok(result));
    }

    [HttpGet("project-name")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetProjectName()
    {
        var result = await repository.GetProjectNameAsync();
        if (string.IsNullOrWhiteSpace(result))
        {
            return NotFound(new { message = "Project.prjctname is not configured." });
        }

        return Ok(ApiResponse<string>.Ok(result));
    }

    [HttpGet("meters")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> Search([FromQuery] MeterTrackerSearchRequest request)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);
        var parameters = ToSearchParams(request, page, pageSize);
        var (rows, totalCount) = await repository.SearchTrackerAsync(parameters);
        return Ok(ApiResponse<PagedResponse<MeterTrackerRowDto>>.Ok(new PagedResponse<MeterTrackerRowDto>
        {
            Items = rows,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }));
    }

    [HttpGet("hierarchy")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetHierarchy(
        [FromQuery] string level,
        [FromQuery] string? parentValue)
    {
        var result = await repository.GetTrackerHierarchyNodesAsync(level, parentValue);
        return Ok(ApiResponse<IEnumerable<HierarchyNodeDto>>.Ok(result));
    }

    [HttpGet("export-excel")]
    [Authorize(Policy = "metertracker:export")]
    public async Task<IActionResult> ExportExcel([FromQuery] MeterTrackerSearchRequest request)
    {
        var file = await repository.ExportTrackerToExcelAsync(ToSearchParams(request, 1, 1));
        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Meter_Tracker_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    private static MeterTrackerSearchParams ToSearchParams(
        MeterTrackerSearchRequest request,
        int page,
        int pageSize) =>
        new(
            request.MeterNo,
            request.ConsumerNo,
            request.Search,
            request.InstallTypes,
            request.DateFrom,
            request.DateTo,
            request.Status,
            request.L1,
            request.L2,
            request.L3,
            request.L4,
            request.L5,
            page,
            pageSize);
}
