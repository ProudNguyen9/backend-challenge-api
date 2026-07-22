using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Customers;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CustomerResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var customer = await _customerService.CreateAsync(
            userId,
            request,
            cancellationToken);

        var response =
            ApiResponse<CustomerResponse>.SuccessResponse(
                customer,
                "Customer created successfully.");

        return CreatedAtRoute(
            "GetCustomerById",
            new { id = customer.Id },
            response);

    }

    [HttpGet("{id}", Name = "GetCustomerById")]
    [ProducesResponseType(typeof(ApiResponse<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
     Guid id,
     CancellationToken cancellationToken)
    {
        var customer = await _customerService.GetByIdAsync(
            id,
            cancellationToken);

        if (customer is null)
        {
            return NotFound(
                ApiResponse<object>.ErrorResponse(
                    "Customer not found."));
        }

        return Ok(
            ApiResponse<CustomerResponse>.SuccessResponse(customer));
    }
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<CustomerResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] CustomerQueryRequest request,
        CancellationToken cancellationToken)
    {
        var customers = await _customerService.GetAllAsync(request, cancellationToken);

        return Ok(
            ApiResponse<PagedResponse<CustomerResponse>>.SuccessResponse(
                customers,
                "Customers retrieved successfully."));
    }
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<CustomerResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var customer = await _customerService.UpdateAsync(
            id,
            userId,
            request,
            cancellationToken);

        if (customer is null)
        {
            return NotFound(
                ApiResponse<object>.ErrorResponse("Customer not found."));
        }

        return Ok(
            ApiResponse<CustomerResponse>.SuccessResponse(
                customer,
                "Customer updated successfully."));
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

        await _customerService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        return Ok(
            ApiResponse<object>.SuccessResponse(
                null,
                "Customer deleted successfully."));
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }

}
