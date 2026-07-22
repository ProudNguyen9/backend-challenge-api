using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Payments;
using BackendChallenge.Api.Models.Dtos.SalesOrders;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/sales-orders")]
public class SalesOrdersController : ControllerBase
{
    private readonly ISalesOrderService _salesOrderService;

    public SalesOrdersController(ISalesOrderService salesOrderService)
    {
        _salesOrderService = salesOrderService;
    }

    [HttpPost]
    [Authorize(Policy = "CanCreateSalesOrder")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateSalesOrderRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _salesOrderService.CreateAsync(
            userId,
            request,
            cancellationToken);

        return Created(
            string.Empty,
            ApiResponse<SalesOrderResponse>.SuccessResponse(
                result,
                "Sales order created successfully."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<SalesOrderResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] SalesOrderQueryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _salesOrderService.GetAllAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<SalesOrderResponse>>.SuccessResponse(
            result,
            "Sales orders retrieved successfully."));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _salesOrderService.GetByIdAsync(id, cancellationToken);

        if (result is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Sales order not found."));
        }

        return Ok(ApiResponse<SalesOrderResponse>.SuccessResponse(result));
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "CanApproveOrders")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderResponse>), StatusCodes.Status200OK)]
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

        var result = await _salesOrderService.ConfirmAsync(
            id,
            userId,
            cancellationToken);

        return Ok(ApiResponse<SalesOrderResponse>.SuccessResponse(
            result,
            "Sales order confirmed successfully."));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "CanApproveOrders")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderResponse>), StatusCodes.Status200OK)]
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

        var result = await _salesOrderService.CancelAsync(
            id,
            userId,
            cancellationToken);

        return Ok(ApiResponse<SalesOrderResponse>.SuccessResponse(
            result,
            "Sales order cancelled successfully."));
    }

    [HttpPost("{id:guid}/payments")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<SalesOrderPaymentResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreatePaymentAsync(
        Guid id,
        [FromBody] CreateSalesOrderPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(ApiResponse<object>.ErrorResponse("Invalid token."));
        }

        var result = await _salesOrderService.CreatePaymentAsync(
            id,
            userId,
            request,
            cancellationToken);

        return Created(
            string.Empty,
            ApiResponse<SalesOrderPaymentResponse>.SuccessResponse(
                result,
                "Sales order payment created successfully."));
    }

    [HttpGet("{id:guid}/payments")]
    [Authorize(Policy = "CanViewAccounting")]
    [ProducesResponseType(typeof(ApiResponse<List<SalesOrderPaymentResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _salesOrderService.GetPaymentsAsync(id, cancellationToken);

        return Ok(ApiResponse<List<SalesOrderPaymentResponse>>.SuccessResponse(
            result,
            "Sales order payments retrieved successfully."));
    }

}
