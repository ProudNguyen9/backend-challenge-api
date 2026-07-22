using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Inventory;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpPost("import")]
    [Authorize(Policy = "CanManageInventory")]
    [ProducesResponseType(typeof(ApiResponse<InventoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ImportAsync(
        [FromBody] InventoryImportRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _inventoryService.ImportAsync(
            userId,
            request,
            cancellationToken);

        return Ok(ApiResponse<InventoryResponse>.SuccessResponse(
            result,
            "Inventory imported successfully."));
    }

    [HttpPost("export")]
    [Authorize(Policy = "CanManageInventory")]
    [ProducesResponseType(typeof(ApiResponse<InventoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportAsync(
        [FromBody] InventoryExportRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _inventoryService.ExportAsync(
            userId,
            request,
            cancellationToken);

        return Ok(ApiResponse<InventoryResponse>.SuccessResponse(
            result,
            "Inventory exported successfully."));
    }

    [HttpGet("products/{productId:guid}")]
    [Authorize(Policy = "CanViewInventory")]
    [ProducesResponseType(typeof(ApiResponse<InventoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetByProductIdAsync(productId, cancellationToken);

        if (result is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Inventory not found."));
        }

        return Ok(ApiResponse<InventoryResponse>.SuccessResponse(result));
    }

    [HttpGet("transactions")]
    [Authorize(Policy = "CanViewInventory")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<StockTransactionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransactionsAsync(
        [FromQuery] StockTransactionQueryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetTransactionsAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<StockTransactionResponse>>.SuccessResponse(
            result,
            "Transactions retrieved successfully."));
    }
}
