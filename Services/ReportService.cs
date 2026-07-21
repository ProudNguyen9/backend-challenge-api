using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;

namespace BackendChallenge.Api.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;
    private readonly IInventoryRepository _inventoryRepository;
    public ReportService(IReportRepository reportRepository, IInventoryRepository inventoryRepository)
    {
        _reportRepository = reportRepository;
        _inventoryRepository = inventoryRepository;
    }

    public async Task<RevenueReportResponse> GetRevenueReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new AppException(
             "fromDate or toDate invalid ", StatusCodes.Status400BadRequest
            );
        }

        var orders = await _reportRepository.GetConfirmedSalesOrdersAsync(
            fromDate,
            toDate,
            cancellationToken);

        var totalOrders = orders.Count;
        var totalRevenue = orders.Sum(order => order.TotalAmount);

        return new RevenueReportResponse
        {
            FromDate = fromDate,
            ToDate = toDate,
            TotalOrders = totalOrders,
            TotalRevenue = totalRevenue,
            AverageOrderValue = totalOrders == 0
                ? 0
                : totalRevenue / totalOrders
        };
    }
    public async Task<IEnumerable<LowStockProductResponse>> GetLowStockReportAsync(
        decimal threshold,
        CancellationToken cancellationToken = default)
    {

         if (threshold < 0)
        {
             throw new AppException("threshold invalid " , StatusCodes.Status400BadRequest);
        }
        var lowStockInventories = await _inventoryRepository.GetLowStockInventoriesAsync(
            threshold,
            cancellationToken);

        return lowStockInventories
            .OrderBy(i => i.Quantity)
            .Select(i => new LowStockProductResponse
            {
                ProductId = i.ProductId,
                ProductName = i.Product?.Name ?? "Unknown Product",
                Sku = i.Product?.Sku ?? string.Empty,
                CurrentStock = i.Quantity,
                UpdatedAt = i.UpdatedAt,
                Threshold = threshold
            });
    }
}
