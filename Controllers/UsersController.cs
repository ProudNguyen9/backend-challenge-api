using BackendChallenge.Api.Models.DTOs.Auth;
using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IRoleService _roleService;

    public UsersController(IRoleService roleService)
    {
        
        _roleService = roleService;
    }

    [HttpPost("{id:guid}/roles")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignRoleAsync(
        Guid id,
        [FromBody] AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _roleService.AssignRoleAsync(
            id,
            request,
            cancellationToken);

        return Ok(
            ApiResponse<UserProfileResponse>.SuccessResponse(
                user,
                "Role assigned successfully."));
    }
}
