using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Responses;
using Microsoft.AspNetCore.Mvc;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public HealthController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetHealthAsync(
        CancellationToken cancellationToken)
    {
        var connected = await _dbContext.Database
            .CanConnectAsync(cancellationToken);

        if (!connected)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                ApiResponse<object>.ErrorResponse(
                    "Database connection failed.",
                    new[] { "Cannot connect to PostgreSQL." }));
        }

        return Ok(
            ApiResponse<object>.SuccessResponse(new
            {
                api = "healthy",
                database = "connected",
                timestamp = DateTime.UtcNow
            }));
    }
}
