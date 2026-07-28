using BackendChallenge.Api.Models.Dtos.Jobs;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IDailySummaryService
{
    Task<DailySummaryJobResult> GenerateDailySummaryAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default);
}
