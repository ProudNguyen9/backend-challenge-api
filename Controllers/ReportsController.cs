using System.Security.Claims;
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
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<LowStockProductResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetLowStockReportAsync(
        [FromQuery] LowStockReportQueryRequest request,
        CancellationToken cancellationToken = default)
    {

        var result = await _reportService.GetLowStockReportAsync(request, cancellationToken);

        return Ok(
            ApiResponse<PagedResponse<LowStockProductResponse>>.SuccessResponse(
                result,
                "Low stock inventory report retrieved successfully."));
    }
    [HttpGet("sales/export")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportSalesReportAsync(
     [FromQuery] DateTimeOffset? fromDate,
     [FromQuery] DateTimeOffset? toDate,
     CancellationToken cancellationToken)
    {
        var exportedBy = User.FindFirstValue(ClaimTypes.Name)
            ?? User.FindFirstValue(ClaimTypes.Email)
            ?? "Unknown";

        var fileBytes = await _reportService.ExportSalesReportExcelAsync(
            fromDate,
            toDate,
            exportedBy,
            cancellationToken);

        var fileName = BuildSalesReportFileName(fromDate, toDate);

        return File(
            fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private static string BuildSalesReportFileName(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate)
    {
        var from = fromDate?.ToString("yyyyMMdd") ?? "all";
        var to = toDate?.ToString("yyyyMMdd") ?? "all";

        return $"sales-report-{from}-{to}.xlsx";
    }

}
