using BackendChallenge.Api.Models.Dtos.Inventory;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IInventoryService
{
    Task<InventoryResponse> ImportAsync(Guid userId, InventoryImportRequest request, CancellationToken cancellationToken = default);
    Task<InventoryResponse> ExportAsync(Guid userId, InventoryExportRequest request, CancellationToken cancellationToken = default);
    Task<InventoryResponse?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<PagedResponse<StockTransactionResponse>> GetTransactionsAsync(
        StockTransactionQueryRequest request,
        CancellationToken cancellationToken = default);
}
