using BackendChallenge.Api.Models.Dtos.Jobs;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/jobs")]
public class JobsController : ControllerBase
{
    private readonly IDailySummaryService _dailySummaryService;

    public JobsController(IDailySummaryService dailySummaryService)
    {
        _dailySummaryService = dailySummaryService;
    }

    [HttpPost("daily-summary/run")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<DailySummaryJobResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RunDailySummaryAsync(
        CancellationToken cancellationToken)
    {
        var summaryDate = DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await _dailySummaryService.GenerateDailySummaryAsync(
            summaryDate,
            cancellationToken);

        return Ok(
            ApiResponse<DailySummaryJobResult>.SuccessResponse(
                result,
                "Daily summary job executed successfully."));
    }
}
