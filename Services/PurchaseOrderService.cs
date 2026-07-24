using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using BackendChallenge.Api.Data;

namespace BackendChallenge.Api.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreatePurchaseOrderRequest> _validator;
    private readonly AppDbContext _dbContext;

    public PurchaseOrderService(
        IPurchaseOrderRepository purchaseOrderRepository,
        IInventoryRepository inventoryRepository,
        IProductRepository productRepository,
        AppDbContext dbContext,
        IMapper mapper,
        IValidator<CreatePurchaseOrderRequest> validator)
    {
        _purchaseOrderRepository = purchaseOrderRepository;
        _inventoryRepository = inventoryRepository;
        _productRepository = productRepository;
        _mapper = mapper;
        _validator = validator;
        _dbContext = dbContext;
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

        var productIds = request.Items
     .Select(x => x.ProductId)
     .Distinct()
     .ToList();

        var existingProductIds = await _productRepository.GetExistingIdsAsync(
            productIds,
            cancellationToken);

        var missingProductIds = productIds
            .Except(existingProductIds)
            .ToList();

        if (missingProductIds.Count > 0)
        {
            throw new AppException(
                "One or more products were not found.",
                StatusCodes.Status404NotFound);
        }

        var purchaseOrder = new PurchaseOrder
        {
            OrderNumber = GenerateOrderNumber(),
            SupplierId = request.SupplierId,
            CreatedBy = userId,
            Status = OrderStatuses.Draft,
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

        return _mapper.Map<PurchaseOrderResponse>(createdOrder!);
    }

    public async Task<PagedResponse<PurchaseOrderResponse>> GetAllAsync(
        PurchaseOrderQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);
        if (request.FromDate.HasValue &&
                request.ToDate.HasValue &&
                request.ToDate.Value < request.FromDate.Value)
            {
                throw new AppException(
                    "ToDate must be greater than or equal to FromDate.",
                    StatusCodes.Status400BadRequest);
            }

        var (orders, totalItems) = await _purchaseOrderRepository.GetPagedAsync(
            request.Status,
            request.FromDate,
            request.ToDate,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<PurchaseOrderResponse>>(orders);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<PurchaseOrderResponse>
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

    public async Task<PurchaseOrderResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id, cancellationToken);

        return order is null ? null : _mapper.Map<PurchaseOrderResponse>(order);
    }

    public async Task<PurchaseOrderResponse> ConfirmAsync(
    Guid id,
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        try
        {
            var order = await _purchaseOrderRepository.GetByIdForUpdateAsync(
                id,
                cancellationToken);

            if (order is null)
            {
                throw new AppException(
                    "Purchase order not found.",
                    StatusCodes.Status404NotFound);
            }

            if (order.Status == OrderStatuses.Confirmed)
            {
                throw new AppException(
                    "Purchase order is already confirmed.",
                    StatusCodes.Status400BadRequest);
            }

            if (order.Status == OrderStatuses.Cancelled)
            {
                throw new AppException(
                    "Cancelled purchase order cannot be confirmed.",
                    StatusCodes.Status400BadRequest);
            }

            foreach (var item in order.Items)
            {
                var inventory = await _inventoryRepository.GetByProductIdForUpdateAsync(
                    item.ProductId,
                    cancellationToken);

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

                    await _inventoryRepository.AddInventoryAsync(
                        inventory,
                        cancellationToken);
                }
                else
                {
                    inventory.Quantity = quantityAfter;
                    inventory.UpdatedAt = DateTimeOffset.UtcNow;

                    await _inventoryRepository.UpdateInventoryAsync(
                        inventory,
                        cancellationToken);
                }

                await _inventoryRepository.AddTransactionAsync(
                    new StockTransaction
                    {
                        ProductId = item.ProductId,
                        CreatedBy = userId,
                        TransactionType = StockTransactionTypes.Import,
                        Quantity = item.Quantity,
                        QuantityBefore = quantityBefore,
                        QuantityAfter = quantityAfter,
                        ReferenceType = ReferenceTypes.PurchaseOrder,
                        ReferenceId = order.Id,
                        Reason = $"Confirm purchase order {order.OrderNumber}"
                    },
                    cancellationToken);
            }

            order.Status = OrderStatuses.Confirmed;
            order.ConfirmedAt = DateTimeOffset.UtcNow;
            order.UpdatedAt = DateTimeOffset.UtcNow;
            order.UpdatedBy = userId;

            await _purchaseOrderRepository.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return _mapper.Map<PurchaseOrderResponse>(order);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }


    public async Task<PurchaseOrderResponse> CancelAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var order = await _purchaseOrderRepository.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            throw new AppException("Purchase order not found.", StatusCodes.Status404NotFound);
        }

        if (order.Status == OrderStatuses.Confirmed)
        {
            throw new AppException("Confirmed purchase order cannot be cancelled.", StatusCodes.Status400BadRequest);
        }

        if (order.Status == OrderStatuses.Cancelled)
        {
            throw new AppException("Purchase order is already cancelled.", StatusCodes.Status400BadRequest);
        }

        order.Status = OrderStatuses.Cancelled;
        order.CancelledAt = DateTimeOffset.UtcNow;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.UpdatedBy = userId;

        await _purchaseOrderRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<PurchaseOrderResponse>(order);
    }

    private static string GenerateOrderNumber()
    {
        return $"PO-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}";
    }
}
