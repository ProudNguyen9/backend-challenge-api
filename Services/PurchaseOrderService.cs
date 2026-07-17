using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;

namespace BackendChallenge.Api.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
  private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IValidator<CreatePurchaseOrderRequest> _validator;

    public PurchaseOrderService(
        IPurchaseOrderRepository purchaseOrderRepository,
        IInventoryRepository inventoryRepository,
        IValidator<CreatePurchaseOrderRequest> validator)
    {
        _purchaseOrderRepository = purchaseOrderRepository;
        _inventoryRepository = inventoryRepository;
        _validator = validator;
    }

    public async Task<PurchaseOrderResponse> CreateAsync(
        Guid userId,
        CreatePurchaseOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var supplierExists = await _purchaseOrderRepository
            .SupplierExistsAsync(request.SupplierId, cancellationToken);

        if (!supplierExists)
        {
            throw new AppException("Supplier not found.", StatusCodes.Status404NotFound);
        }

        foreach (var item in request.Items)
        {
            var productExists = await _inventoryRepository
                .ProductExistsAsync(item.ProductId, cancellationToken);

            if (!productExists)
            {
                throw new AppException("Product not found.", StatusCodes.Status404NotFound);
            }
        }

        var purchaseOrder = new PurchaseOrder
        {
            OrderNumber = GenerateOrderNumber(),
            SupplierId = request.SupplierId,
            CreatedBy = userId,
            Status = "DRAFT",
            OrderDate = DateTimeOffset.UtcNow,
            Note = request.Note?.Trim(),
            Items = request.Items.Select(item => new PurchaseOrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.Quantity * item.UnitPrice
            }).ToList()
        };

        purchaseOrder.TotalAmount = purchaseOrder.Items.Sum(x => x.LineTotal);

        await _purchaseOrderRepository.AddAsync(purchaseOrder, cancellationToken);
        await _purchaseOrderRepository.SaveChangesAsync(cancellationToken);

        var createdOrder = await _purchaseOrderRepository
            .GetByIdAsync(purchaseOrder.Id, cancellationToken);

        return MapToResponse(createdOrder!);
    }

    public async Task<List<PurchaseOrderResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var orders = await _purchaseOrderRepository.GetAllAsync(cancellationToken);

        return orders.Select(MapToResponse).ToList();
    }

    public async Task<PurchaseOrderResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id, cancellationToken);

        return order is null ? null : MapToResponse(order);
    }

    public async Task<PurchaseOrderResponse> ConfirmAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            throw new AppException("Purchase order not found.", StatusCodes.Status404NotFound);
        }

        if (order.Status == "CONFIRMED")
        {
            throw new AppException("Purchase order is already confirmed.", StatusCodes.Status400BadRequest);
        }

        if (order.Status == "CANCELLED")
        {
            throw new AppException("Cancelled purchase order cannot be confirmed.", StatusCodes.Status400BadRequest);
        }

        foreach (var item in order.Items)
        {
            var inventory = await _inventoryRepository
                .GetByProductIdAsync(item.ProductId, cancellationToken);

            var quantityBefore = inventory?.Quantity ?? 0;
            var quantityAfter = quantityBefore + item.Quantity;

            if (inventory is null)
            {
                inventory = new Inventory
                {
                    ProductId = item.ProductId,
                    Quantity = quantityAfter,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                await _inventoryRepository.AddInventoryAsync(inventory, cancellationToken);
            }
            else
            {
                inventory.Quantity = quantityAfter;
                inventory.UpdatedAt = DateTimeOffset.UtcNow;

                await _inventoryRepository.UpdateInventoryAsync(inventory, cancellationToken);
            }

            await _inventoryRepository.AddTransactionAsync(new StockTransaction
            {
                ProductId = item.ProductId,
                CreatedBy = userId,
                TransactionType = "IMPORT",
                Quantity = item.Quantity,
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter,
                ReferenceType = "PURCHASE_ORDER",
                ReferenceId = order.Id,
                Reason = $"Confirm purchase order {order.OrderNumber}"
            }, cancellationToken);
        }

        order.Status = "CONFIRMED";
        order.ConfirmedAt = DateTimeOffset.UtcNow;
        order.UpdatedAt = DateTimeOffset.UtcNow;

        await _purchaseOrderRepository.SaveChangesAsync(cancellationToken);

        return MapToResponse(order);
    }

    public async Task<PurchaseOrderResponse> CancelAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            throw new AppException("Purchase order not found.", StatusCodes.Status404NotFound);
        }

        if (order.Status == "CONFIRMED")
        {
            throw new AppException("Confirmed purchase order cannot be cancelled.", StatusCodes.Status400BadRequest);
        }

        if (order.Status == "CANCELLED")
        {
            throw new AppException("Purchase order is already cancelled.", StatusCodes.Status400BadRequest);
        }

        order.Status = "CANCELLED";
        order.CancelledAt = DateTimeOffset.UtcNow;
        order.UpdatedAt = DateTimeOffset.UtcNow;

        await _purchaseOrderRepository.SaveChangesAsync(cancellationToken);

        return MapToResponse(order);
    }

    private static string GenerateOrderNumber()
    {
        return $"PO-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}";
    }

    private static PurchaseOrderResponse MapToResponse(PurchaseOrder order)
    {
        return new PurchaseOrderResponse
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            SupplierId = order.SupplierId,
            SupplierName = order.Supplier?.Name ?? string.Empty,
            CreatedBy = order.CreatedBy,
            Status = order.Status,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            Note = order.Note,
            ConfirmedAt = order.ConfirmedAt,
            CancelledAt = order.CancelledAt,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            Items = order.Items.Select(item => new PurchaseOrderItemResponse
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductName = item.Product?.Name ?? string.Empty,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            }).ToList()
        };
    }
}
