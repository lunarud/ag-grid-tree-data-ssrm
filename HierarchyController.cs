using Microsoft.AspNetCore.Mvc;
using HierarchyApp.Models;
using HierarchyApp.Services;

namespace HierarchyApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HierarchyController : ControllerBase
{
    private readonly HierarchyService _hierarchyService;

    public HierarchyController(HierarchyService hierarchyService)
    {
        _hierarchyService = hierarchyService;
    }

    [HttpPost("rows")]
    public async Task<ActionResult<ServerSideResponse<HierarchyRowDto>>> GetRows(
        [FromBody] ServerSideRequest request)
    {
        var response = await _hierarchyService.GetRowsAsync(request);
        return Ok(response);
    }

    [HttpPost("rows/filtered")]
    public async Task<ActionResult<ServerSideResponse<HierarchyRowDto>>> GetFilteredRows(
        [FromBody] ServerSideRequest request)
    {
        var response = await _hierarchyService.GetFilteredRowsWithAncestorsAsync(request);
        return Ok(response);
    }

    [HttpPost("seed")]
    public async Task<ActionResult> SeedData()
    {
        await _hierarchyService.SeedDataAsync();
        return Ok(new { message = "Sample data seeded successfully" });
    }
}
