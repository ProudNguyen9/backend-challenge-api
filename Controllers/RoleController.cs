using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/roles")]
public class RoleController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RoleController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    [Authorize(Policy = "CanViewRoles")]
    [ProducesResponseType(typeof(ApiResponse<List<RoleResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllRolesAsync(CancellationToken cancellationToken)
    {
        var roles = await _roleService.GetAllRoleAsync(cancellationToken);

        return Ok(
            ApiResponse<List<RoleResponse>>.SuccessResponse(
                roles,
                "Roles retrieved successfully."));
    }
}
