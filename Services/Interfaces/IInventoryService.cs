using BackendChallenge.Api.Models.Dtos.Inventory;

namespace BackendChallenge.Api.Services.Interfaces;
public interface IInventoryService
{
    Task<InventoryResponse> ImportAsync(InventoryImportRequest request, CancellationToken cancellationToken = default);
    Task<InventoryResponse> ExportAsync(InventoryExportRequest request, CancellationToken cancellationToken = default);
    Task<InventoryResponse?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<List<StockTransactionResponse>> GetTransactionsAsync(CancellationToken cancellationToken = default);
}