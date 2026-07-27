using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using ClosedXML.Excel;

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

        var confirmedOrders = orders.Count;
        var paidOrders = orders.Count(order => order.PaymentStatus == PaymentStatuses.Paid);
        var partiallyPaidOrders = orders.Count(order => order.PaymentStatus == PaymentStatuses.Partial);
        var unpaidOrders = orders.Count(order => order.PaymentStatus == PaymentStatuses.Unpaid);

        var confirmedOrderRevenue = orders.Sum(order => order.TotalAmount);
        var collectedRevenue = orders.Sum(order => order.Payments.Sum(payment => payment.Amount));
        var outstandingRevenue = confirmedOrderRevenue - collectedRevenue;



        return new RevenueReportResponse
        {
            FromDate = fromDate,
            ToDate = toDate,
            RevenueBasis = "CONFIRMED_SALES_ORDERS",
            Description = "Revenue is calculated from confirmed sales orders and their collected payments.",
            ConfirmedOrders = confirmedOrders,
            PaidOrders = paidOrders,
            PartiallyPaidOrders = partiallyPaidOrders,
            UnpaidOrders = unpaidOrders,
            ConfirmedOrderRevenue = confirmedOrderRevenue,
            CollectedRevenue = collectedRevenue,
            OutstandingRevenue = outstandingRevenue,
            AverageConfirmedOrderValue = confirmedOrders == 0
        ? 0
        : confirmedOrderRevenue / confirmedOrders
        };


    }
    public async Task<PagedResponse<LowStockProductResponse>> GetLowStockReportAsync(
        LowStockReportQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (lowStockInventories, totalItems) = await _inventoryRepository.GetLowStockInventoriesAsync(
            page,
            limit,
            cancellationToken,
            request.Threshold
            );

        var items = lowStockInventories
            .OrderBy(i => i.Quantity)
            .Select(i => new LowStockProductResponse
            {
                ProductId = i.ProductId,
                ProductName = i.Product?.Name ?? "Unknown Product",
                Sku = i.Product?.Sku ?? string.Empty,
                CurrentStock = i.Quantity,
                MinimumStock = i.Product?.MinimumStock ?? 0,
                UpdatedAt = i.UpdatedAt,
                Threshold = request.Threshold ?? i.Product?.MinimumStock ?? 0

            })
            .ToList();

        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<LowStockProductResponse>
        {
            Items = items,
            Page = page,
            Limit = limit,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }
    public async Task<byte[]> ExportSalesReportExcelAsync(
    DateTimeOffset? fromDate,
    DateTimeOffset? toDate,
    string exportedBy,
    CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            throw new AppException(
                "fromDate or toDate invalid ",
                StatusCodes.Status400BadRequest);
        }

        var orders = await _reportRepository.GetSalesOrdersForExportAsync(
            fromDate,
            toDate,
            cancellationToken);

        var rows = MapSalesExportRows(orders);

        return BuildSalesReportExcelFromTemplate(rows, fromDate, toDate, exportedBy);

    }
    private static List<SalesExportReportRow> MapSalesExportRows(IEnumerable<SalesOrder> orders)
    {
        var rows = new List<SalesExportReportRow>();

        foreach (var order in orders)
        {
            foreach (var item in order.Items)
            {
                rows.Add(new SalesExportReportRow
                {

                    OrderNumber = order.OrderNumber,
                    OrderDate = order.OrderDate,
                    OrderStatus = order.Status,
                    PaymentStatus = order.PaymentStatus,
                    CustomerCode = order.Customer?.Code ?? string.Empty,
                    CustomerName = order.Customer?.Name ?? string.Empty,
                    CustomerPhone = order.Customer?.Phone,
                    ProductSku = item.Product?.Sku ?? string.Empty,
                    ProductName = item.Product?.Name ?? string.Empty,
                    CategoryName = item.Product?.Category?.Name ?? string.Empty,
                    UnitName = item.Product?.Unit?.Name ?? string.Empty,
                    UnitSymbol = item.Product?.Unit?.Symbol ?? string.Empty,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal,
                    CreatedByName = order.Creator?.FullName ?? string.Empty
                });
            }
        }

        return rows;
    }
    private static byte[] BuildSalesReportExcelFromTemplate(
        List<SalesExportReportRow> rows,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
         string exportedBy
        )
    {
        var templatePath = Path.Combine(
            AppContext.BaseDirectory,
            "Template_Report",
            "Sales_Report_Template.xlsx");

        if (!File.Exists(templatePath))
        {
            templatePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Template_Report",
                "Sales_Report_Template.xlsx");
        }

        if (!File.Exists(templatePath))
        {
            throw new AppException(
                "Sales report template not found.",
                StatusCodes.Status500InternalServerError);
        }

        using var workbook = new XLWorkbook(templatePath);
        var worksheet = workbook.Worksheet(1);
        worksheet.Cell("B5").Value = "Công ty ERP";
        worksheet.Cell("B6").Value = fromDate?.LocalDateTime.ToString("dd/MM/yyyy") ?? "All";
        worksheet.Cell("B7").Value = toDate?.LocalDateTime.ToString("dd/MM/yyyy") ?? "All";
        worksheet.Cell("B8").Value = string.IsNullOrWhiteSpace(exportedBy) ? "System" : exportedBy;
        const int dataStartRow = 12;

        var currentRow = dataStartRow;

        foreach (var row in rows)
        {
            worksheet.Cell(currentRow, 1).Value = row.OrderNumber;
            worksheet.Cell(currentRow, 2).Value = row.OrderDate.LocalDateTime;
            worksheet.Cell(currentRow, 3).Value = row.OrderStatus;
            worksheet.Cell(currentRow, 4).Value = row.PaymentStatus;
            worksheet.Cell(currentRow, 5).Value = row.CustomerCode;
            worksheet.Cell(currentRow, 6).Value = row.CustomerName;
            worksheet.Cell(currentRow, 7).Value = row.CustomerPhone ?? string.Empty;
            worksheet.Cell(currentRow, 8).Value = row.ProductSku;
            worksheet.Cell(currentRow, 9).Value = row.ProductName;
            worksheet.Cell(currentRow, 10).Value = row.CategoryName;
            worksheet.Cell(currentRow, 11).Value = string.IsNullOrWhiteSpace(row.UnitSymbol)
                ? row.UnitName
                : row.UnitSymbol;
            worksheet.Cell(currentRow, 12).Value = row.Quantity;
            worksheet.Cell(currentRow, 13).Value = row.UnitPrice;
            worksheet.Cell(currentRow, 14).Value = row.LineTotal;
            worksheet.Cell(currentRow, 15).Value = row.CreatedByName;

            currentRow++;
        }

        if (rows.Count > 0)
        {
            var lastRow = currentRow - 1;

            worksheet.Range(dataStartRow, 1, lastRow, 15).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            worksheet.Range(dataStartRow, 1, lastRow, 15).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            worksheet.Range(dataStartRow, 2, lastRow, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            worksheet.Range(dataStartRow, 12, lastRow, 12).Style.NumberFormat.Format = "#,##0.##";
            worksheet.Range(dataStartRow, 13, lastRow, 14).Style.NumberFormat.Format = "#,##0";
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();

    }

}
