using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IPurchaseOrderService
{
    Task<PurchaseOrderResponse> CreateAsync(Guid userId, CreatePurchaseOrderRequest request,
     CancellationToken cancellationToken = default);

    Task<PagedResponse<PurchaseOrderResponse>> GetAllAsync(
        PurchaseOrderQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PurchaseOrderResponse> ConfirmAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<PurchaseOrderResponse> CancelAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
}
