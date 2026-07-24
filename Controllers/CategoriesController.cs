using System.Security.Claims;
using BackendChallenge.Api.Models.Dtos.Categories;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var category = await _categoryService.CreateAsync(
            userId,
            request,
            cancellationToken);

        var response = ApiResponse<CategoryResponse>.SuccessResponse(
            category,
            "Category created successfully.");

        return CreatedAtRoute(
            "GetCategoryById",
            new { id = category.Id },
            response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<CategoryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync(
        [FromQuery] CategoryQueryRequest request,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(request, cancellationToken);

        return Ok(ApiResponse<PagedResponse<CategoryResponse>>.SuccessResponse(
            categories,
            "Categories retrieved successfully."));
    }

    [HttpGet("{id}", Name = "GetCategoryById")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var category = await _categoryService.GetByIdAsync(id, cancellationToken);

        if (category is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found."));
        }

        return Ok(ApiResponse<CategoryResponse>.SuccessResponse(category));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var category = await _categoryService.UpdateAsync(
            id,
            userId,
            request,
            cancellationToken);

        if (category is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found."));
        }

        return Ok(ApiResponse<CategoryResponse>.SuccessResponse(
            category,
            "Category updated successfully."));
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

        var deleted = await _categoryService.DeleteAsync(
            id,
            userId,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found."));
        }

        return Ok(ApiResponse<object>.SuccessResponse(
            null,
            "Category deleted successfully."));
    }

    private Guid? GetCurrentUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out var userId)
            ? userId
            : null;
    }
}
