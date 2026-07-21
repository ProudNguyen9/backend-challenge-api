using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("revenue")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<RevenueReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRevenueReportAsync(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetRevenueReportAsync(
            fromDate,
            toDate,
            cancellationToken);

        return Ok(
            ApiResponse<RevenueReportResponse>.SuccessResponse(
                result,
                "Revenue report retrieved successfully."));
    }
    [HttpGet("inventory-low-stock")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<LowStockProductResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLowStockReportAsync(
        [FromQuery] decimal threshold = 10, 
        CancellationToken cancellationToken = default)
    {
        
        var result = await _reportService.GetLowStockReportAsync(threshold, cancellationToken);

        return Ok(
            ApiResponse<IEnumerable<LowStockProductResponse>>.SuccessResponse(
                result,
                "Low stock inventory report retrieved successfully."));
        }
}
