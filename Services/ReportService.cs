using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;

namespace BackendChallenge.Api.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;

    public ReportService(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public async Task<RevenueReportResponse> GetRevenueReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate )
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
}
