using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Products;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProductResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var product = await _productService.CreateAsync(
            userId,
            request,
            cancellationToken);

        var response = ApiResponse<ProductResponse>.SuccessResponse(
            product,
            "Product created successfully.");

        return CreatedAtRoute(
            "GetProductById",
            new { id = product.Id },
            response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<ProductResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] ProductQueryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetAllAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<ProductResponse>>.SuccessResponse(
            result,
            "Products retrieved successfully."));
    }

    [HttpGet("{id}", Name = "GetProductById")]
    [ProducesResponseType(typeof(ApiResponse<ProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);

        if (product is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Product not found."));
        }

        return Ok(ApiResponse<ProductResponse>.SuccessResponse(product));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<ProductResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var product = await _productService.UpdateAsync(
            id,
            userId,
            request,
            cancellationToken);

        if (product is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Product not found."));
        }

        return Ok(ApiResponse<ProductResponse>.SuccessResponse(
            product,
            "Product updated successfully."));
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var deleted = await _productService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Product not found."));
        }
        return Ok(ApiResponse<object>.SuccessResponse(
            null,
            "Product deleted successfully."));
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }
}
