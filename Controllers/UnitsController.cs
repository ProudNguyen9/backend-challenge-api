using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Units;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/units")]
public class UnitsController : ControllerBase
{
    private readonly IUnitService _unitService;

    public UnitsController(IUnitService unitService)
    {
        _unitService = unitService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UnitResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateUnitRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var unit = await _unitService.CreateAsync(
            userId,
            request,
            cancellationToken);

        var response = ApiResponse<UnitResponse>.SuccessResponse(
            unit,
            "Unit created successfully.");

        return CreatedAtRoute(
            "GetUnitById",
            new { id = unit.Id },
            response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<UnitResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] UnitQueryRequest request,
        CancellationToken cancellationToken)
    {
        var units = await _unitService.GetAllAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<UnitResponse>>.SuccessResponse(
            units,
            "Units retrieved successfully."));
    }

    [HttpGet("{id}", Name = "GetUnitById")]
    [ProducesResponseType(typeof(ApiResponse<UnitResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var unit = await _unitService.GetByIdAsync(id, cancellationToken);

        if (unit is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Unit not found."));
        }

        return Ok(ApiResponse<UnitResponse>.SuccessResponse(unit));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UnitResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateUnitRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var unit = await _unitService.UpdateAsync(
            id,
            userId,
            request,
            cancellationToken);

        if (unit is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Unit not found."));
        }
        return Ok(ApiResponse<UnitResponse>.SuccessResponse(
            unit,
            "Unit updated successfully."));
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

        var deleted = await _unitService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Unit not found."));
        }
        return Ok(ApiResponse<object>.SuccessResponse(
            null,
            "Unit deleted successfully."));
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }
}
