using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IReportService
{
    Task<RevenueReportResponse> GetRevenueReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<LowStockProductResponse>> GetLowStockReportAsync(
        LowStockReportQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<byte[]> ExportSalesReportExcelAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        string exportedBy,
        CancellationToken cancellationToken = default);
}
