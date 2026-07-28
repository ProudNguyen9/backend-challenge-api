using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Reports;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace BackendChallenge.Api.Services;

public class ReportService : IReportService
{
    private const int MaxSalesExportRangeInDays = 31;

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
             "fromDate must be less than or equal to toDate.", StatusCodes.Status400BadRequest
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
        if (!fromDate.HasValue || !toDate.HasValue)
        {
            throw new AppException(
                "fromDate and toDate are required for sales export.",
                StatusCodes.Status400BadRequest);
        }

        if (fromDate > toDate)
        {
            throw new AppException(
                "fromDate must be less than or equal to toDate.",
                StatusCodes.Status400BadRequest);
        }

        if ((toDate.Value - fromDate.Value).TotalDays > MaxSalesExportRangeInDays)
        {
            throw new AppException(
                $"Sales export date range cannot exceed {MaxSalesExportRangeInDays} days.",
                StatusCodes.Status400BadRequest);
        }

        var orders = await _reportRepository.GetSalesOrdersForExportAsync(
            fromDate,
            toDate,
            cancellationToken);

        return await BuildSalesReportExcelAsync(
            MapSalesExportRows(orders),
            fromDate.Value,
            toDate.Value,
            exportedBy,
            cancellationToken);

    }
    private static IEnumerable<SalesExportReportRow> MapSalesExportRows(IEnumerable<SalesOrder> orders)
    {
        foreach (var order in orders)
        {
            foreach (var item in order.Items)
            {
                yield return new SalesExportReportRow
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
                };
            }
        }
    }
    private static async Task<byte[]> BuildSalesReportExcelAsync(
        IEnumerable<SalesExportReportRow> rows,
        DateTimeOffset fromDate,
        DateTimeOffset toDate,
        string exportedBy,
        CancellationToken cancellationToken
        )
    {
        var tempFilePath = Path.Combine(
            Path.GetTempPath(),
            $"sales-report-{Guid.NewGuid():N}.xlsx");

        try
        {
            var templatePath = GetSalesReportTemplatePath();

            File.Copy(templatePath, tempFilePath, overwrite: true);

            using (var spreadsheet = SpreadsheetDocument.Open(tempFilePath, isEditable: true))
            {
                var worksheetPart = spreadsheet.WorkbookPart?.WorksheetParts.FirstOrDefault()
                    ?? throw new AppException(
                        "Sales report template worksheet not found.",
                        StatusCodes.Status500InternalServerError);

                var worksheet = worksheetPart.Worksheet;
                var sheetData = worksheet.GetFirstChild<SheetData>()
                    ?? worksheet.AppendChild(new SheetData());

                SetCellText(worksheet, "B5", "Công ty ERP");
                SetCellText(worksheet, "B6", fromDate.LocalDateTime.ToString("dd/MM/yyyy"));
                SetCellText(worksheet, "B7", toDate.LocalDateTime.ToString("dd/MM/yyyy"));
                SetCellText(worksheet, "B8", string.IsNullOrWhiteSpace(exportedBy) ? "System" : exportedBy);

                const uint dataStartRow = 12;

                var existingDataRows = sheetData
                    .Elements<Row>()
                    .Where(row => row.RowIndex?.Value >= dataStartRow)
                    .ToList();

                foreach (var row in existingDataRows)
                {
                    row.Remove();
                }

                var currentRowIndex = dataStartRow;

                foreach (var row in rows)
                {
                    sheetData.Append(CreateDataRow(row, currentRowIndex));
                    currentRowIndex++;
                }

                worksheet.Save();
            }

            return await File.ReadAllBytesAsync(tempFilePath, cancellationToken);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }
        }
    }

    private static string GetSalesReportTemplatePath()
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

        if (File.Exists(templatePath))
        {
            return templatePath;
        }

        throw new AppException(
            "Sales report template not found.",
            StatusCodes.Status500InternalServerError);
    }

    private static Row CreateDataRow(SalesExportReportRow data, uint rowIndex)
    {
        var row = new Row { RowIndex = rowIndex };

        row.Append(
            CreateTextCell("A", rowIndex, data.OrderNumber),
            CreateTextCell("B", rowIndex, data.OrderDate.LocalDateTime.ToString("dd/MM/yyyy HH:mm")),
            CreateTextCell("C", rowIndex, data.OrderStatus),
            CreateTextCell("D", rowIndex, data.PaymentStatus),
            CreateTextCell("E", rowIndex, data.CustomerCode),
            CreateTextCell("F", rowIndex, data.CustomerName),
            CreateTextCell("G", rowIndex, data.CustomerPhone ?? string.Empty),
            CreateTextCell("H", rowIndex, data.ProductSku),
            CreateTextCell("I", rowIndex, data.ProductName),
            CreateTextCell("J", rowIndex, data.CategoryName),
            CreateTextCell("K", rowIndex, string.IsNullOrWhiteSpace(data.UnitSymbol) ? data.UnitName : data.UnitSymbol),
            CreateNumberCell("L", rowIndex, data.Quantity),
            CreateNumberCell("M", rowIndex, data.UnitPrice),
            CreateNumberCell("N", rowIndex, data.LineTotal),
            CreateTextCell("O", rowIndex, data.CreatedByName));

        return row;
    }

    private static void SetCellText(Worksheet worksheet, string cellReference, string value)
    {
        var cell = worksheet.Descendants<Cell>()
            .FirstOrDefault(cell => cell.CellReference?.Value == cellReference);

        if (cell is null)
        {
            throw new AppException(
                $"Sales report template cell {cellReference} not found.",
                StatusCodes.Status500InternalServerError);
        }

        cell.DataType = CellValues.InlineString;
        cell.InlineString = new InlineString(new Text(value));
        cell.CellValue = null;
    }

    private static Cell CreateTextCell(string columnName, uint rowIndex, string value)
    {
        return new Cell
        {
            CellReference = $"{columnName}{rowIndex}",
            DataType = CellValues.InlineString,
            InlineString = new InlineString(new Text(value))
        };
    }

    private static Cell CreateNumberCell(string columnName, uint rowIndex, decimal value)
    {
        return new Cell
        {
            CellReference = $"{columnName}{rowIndex}",
            CellValue = new CellValue(value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            DataType = CellValues.Number
        };

    }

}
