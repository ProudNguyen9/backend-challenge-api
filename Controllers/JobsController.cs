using BackendChallenge.Api.BackgroundJobs;
using BackendChallenge.Api.Models.Dtos.Jobs;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/jobs")]
public class JobsController : ControllerBase
{
    private readonly IDailySummaryService _dailySummaryService;
    private readonly DailySummaryJobOptions _dailySummaryJobOptions;

    public JobsController(
        IDailySummaryService dailySummaryService,
        IOptions<DailySummaryJobOptions> dailySummaryJobOptions)
    {
        _dailySummaryService = dailySummaryService;
        _dailySummaryJobOptions = dailySummaryJobOptions.Value;
    }

    [HttpPost("daily-summary/run")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<DailySummaryJobResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RunDailySummaryAsync(
        CancellationToken cancellationToken)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_dailySummaryJobOptions.TimeZoneId);
        var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var summaryDate = DateOnly.FromDateTime(nowLocal.DateTime);

        var result = await _dailySummaryService.GenerateDailySummaryAsync(
            summaryDate,
            cancellationToken);

        return Ok(
            ApiResponse<DailySummaryJobResult>.SuccessResponse(
                result,
                "Daily summary job executed successfully."));
    }
}
