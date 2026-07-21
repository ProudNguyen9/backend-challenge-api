using BackendChallenge.Api.Models.Dtos.Reports;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IReportService
{
    Task<RevenueReportResponse> GetRevenueReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<LowStockProductResponse>> GetLowStockReportAsync(
        decimal threshold,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportSalesReportExcelAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        string exportedBy,
        CancellationToken cancellationToken = default);
}
