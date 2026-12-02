using EventManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/reports")]
[Authorize(Roles = "SuperAdmin,Organiser")]
public class ReportsController : ApiControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        if (CurrentUserId is null || CurrentUserRole is null)
        {
            return Unauthorized();
        }

        var summary = await _reportService.GetSummaryAsync(CurrentUserId.Value, CurrentUserRole, ct);
        return Ok(summary);
    }
}
