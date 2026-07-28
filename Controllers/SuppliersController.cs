using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Suppliers;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var supplier = await _supplierService.CreateAsync(
            userId,
            request,
            cancellationToken);

        var response = ApiResponse<SupplierResponse>.SuccessResponse(
            supplier,
            "Supplier created successfully.");

        return CreatedAtRoute(
            "GetSupplierById",
            new { id = supplier.Id },
            response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<SupplierResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] SupplierQueryRequest request,
        CancellationToken cancellationToken)
    {
        var suppliers = await _supplierService.GetAllAsync(
            request,
            cancellationToken);

        return Ok(
            ApiResponse<PagedResponse<SupplierResponse>>.SuccessResponse(
                suppliers,
                "Suppliers retrieved successfully."));
    }

    [HttpGet("{id}", Name = "GetSupplierById")]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var supplier = await _supplierService.GetByIdAsync(
            id,
            cancellationToken);

        if (supplier is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(
                "Supplier not found."));
        }

        return Ok(ApiResponse<SupplierResponse>.SuccessResponse(supplier));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var supplier = await _supplierService.UpdateAsync(
            id,
            userId,
            request,
            cancellationToken);

        if (supplier is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(
                "Supplier not found."));
        }

        return Ok(ApiResponse<SupplierResponse>.SuccessResponse(
            supplier,
            "Supplier updated successfully."));
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var deleted = await _supplierService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(
                "Supplier not found."));
        }

        return Ok(ApiResponse<object>.SuccessResponse(
            null,
            "Supplier deleted successfully."));
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }
}

