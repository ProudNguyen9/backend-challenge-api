using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/purchase-orders")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrderService _purchaseOrderService;

    public PurchaseOrdersController(IPurchaseOrderService purchaseOrderService)
    {
        _purchaseOrderService = purchaseOrderService;
    }

    [HttpPost]
    [Authorize(Policy = "CanManageInventory")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _purchaseOrderService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return Created(
            string.Empty,
            ApiResponse<PurchaseOrderResponse>.SuccessResponse(
                result,
                "Purchase order created successfully."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<PurchaseOrderResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] PurchaseOrderQueryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseOrderService.GetAllAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<PurchaseOrderResponse>>.SuccessResponse(
            result,
            "Purchase orders retrieved successfully."));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseOrderService.GetByIdAsync(id, cancellationToken);

        if (result is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Purchase order not found."));
        }

        return Ok(ApiResponse<PurchaseOrderResponse>.SuccessResponse(result));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "CanApproveOrders")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _purchaseOrderService.ConfirmAsync(
            id,
            userId,
            cancellationToken);

        return Ok(ApiResponse<PurchaseOrderResponse>.SuccessResponse(
            result,
            "Purchase order confirmed successfully."));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "CanApproveOrders")]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _purchaseOrderService.CancelAsync(
            id,
            userId,
            cancellationToken);

        return Ok(ApiResponse<PurchaseOrderResponse>.SuccessResponse(
            result,
            "Purchase order cancelled successfully."));
    }
}
