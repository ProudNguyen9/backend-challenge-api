using BackendChallenge.Api.Models.Dtos.Payments;
using BackendChallenge.Api.Models.Dtos.SalesOrders;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ISalesOrderService
{

    Task<SalesOrderResponse> CreateAsync(Guid userId, CreateSalesOrderRequest request,
            CancellationToken cancellationToken = default);

    Task<List<SalesOrderResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<SalesOrderResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalesOrderResponse> ConfirmAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<SalesOrderResponse> CancelAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SalesOrderPaymentResponse> CreatePaymentAsync(Guid salesOrderId, Guid userId, CreateSalesOrderPaymentRequest request,
    CancellationToken cancellationToken = default);

    Task<List<SalesOrderPaymentResponse>> GetPaymentsAsync(Guid salesOrderId,
        CancellationToken cancellationToken = default);

}