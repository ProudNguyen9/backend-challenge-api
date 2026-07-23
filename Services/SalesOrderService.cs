using AutoMapper;
using BackendChallenge.Api.Data;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Payments;
using BackendChallenge.Api.Models.Dtos.SalesOrders;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly ISalesOrderRepository _salesOrderRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateSalesOrderRequest> _validator;
    private readonly AppDbContext _dbContext;
    private readonly IValidator<CreateSalesOrderPaymentRequest> _paymentValidator;
    public SalesOrderService(
        ISalesOrderRepository salesOrderRepository,
        IInventoryRepository inventoryRepository,
        IMapper mapper,
        AppDbContext dbContext,
         IValidator<CreateSalesOrderPaymentRequest> paymentValidator,
        IValidator<CreateSalesOrderRequest> validator)
    {
        _salesOrderRepository = salesOrderRepository;
        _inventoryRepository = inventoryRepository;
        _mapper = mapper;
        _validator = validator;
        _dbContext = dbContext;
        _paymentValidator = paymentValidator;
    }

    public async Task<SalesOrderResponse> CreateAsync(
        Guid userId,
        CreateSalesOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var customerExists = await _salesOrderRepository
            .CustomerExistsAsync(request.CustomerId, cancellationToken);

        if (!customerExists)
        {
            throw new AppException("Customer not found.", StatusCodes.Status404NotFound);
        }

        var productIds = request.Items
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        var products = await _salesOrderRepository.GetProductsByIdsAsync(
            productIds,
            cancellationToken);

        var productsById = products.ToDictionary(x => x.Id);

        var inventories = await _salesOrderRepository.GetInventoriesByProductIdsAsync(
            productIds,
            cancellationToken);

        var inventoriesByProductId = inventories.ToDictionary(x => x.ProductId);

        var salesOrder = new SalesOrder
        {
            OrderNumber = GenerateOrderNumber(),
            CustomerId = request.CustomerId,
            CreatedBy = userId,
            Status = OrderStatuses.Draft,
            PaymentStatus = PaymentStatuses.Unpaid,
            OrderDate = DateTimeOffset.UtcNow,
            Note = request.Note?.Trim(),
            Items = []
        };

        foreach (var requestItem in request.Items)
        {
            if (!productsById.TryGetValue(requestItem.ProductId, out var product))
            {
                throw new AppException("Product not found.", StatusCodes.Status404NotFound);
            }

            if (!product.IsActive)
            {
                throw new AppException(
                    $"Product {product.Name} is inactive.",
                    StatusCodes.Status400BadRequest);
            }

            inventoriesByProductId.TryGetValue(requestItem.ProductId, out var inventory);
            var currentStock = inventory?.Quantity ?? 0;

            if (currentStock < requestItem.Quantity)
            {
                throw new AppException(
                    $"Product {product.Name} does not have enough stock.",
                    StatusCodes.Status400BadRequest);
            }

            var unitPrice = product.SellingPrice;
            var lineTotal = requestItem.Quantity * unitPrice;

            salesOrder.Items.Add(new SalesOrderItem
            {
                ProductId = product.Id,
                Quantity = requestItem.Quantity,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });
        }

        salesOrder.TotalAmount = salesOrder.Items.Sum(x => x.LineTotal);

        await _salesOrderRepository.AddAsync(salesOrder, cancellationToken);
        await _salesOrderRepository.SaveChangesAsync(cancellationToken);

        var createdOrder = await _salesOrderRepository
            .GetByIdAsync(salesOrder.Id, cancellationToken);

        return _mapper.Map<SalesOrderResponse>(createdOrder!);
    }

    public async Task<PagedResponse<SalesOrderResponse>> GetAllAsync(
        SalesOrderQueryRequest request,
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

        var (orders, totalItems) = await _salesOrderRepository.GetPagedAsync(
            request.Status,
            request.FromDate,
            request.ToDate,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<SalesOrderResponse>>(orders);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<SalesOrderResponse>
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

    public async Task<SalesOrderResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = await _salesOrderRepository.GetByIdAsync(id, cancellationToken);

        return order is null ? null : _mapper.Map<SalesOrderResponse>(order);
    }

    public async Task<SalesOrderResponse> ConfirmAsync(
     Guid id,
     Guid userId,
     CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var order = await _salesOrderRepository.GetByIdForUpdateAsync(id, cancellationToken);

            if (order is null)
            {
                throw new AppException("Sales order not found.", StatusCodes.Status404NotFound);
            }

            if (order.Status == OrderStatuses.Confirmed)
            {
                throw new AppException("Sales order is already confirmed.", StatusCodes.Status400BadRequest);
            }

            if (order.Status == OrderStatuses.Cancelled)
            {
                throw new AppException("Cancelled sales order cannot be confirmed.", StatusCodes.Status400BadRequest);
            }

            if (order.Items.Count == 0)
            {
                throw new AppException("Sales order must have at least one item.", StatusCodes.Status400BadRequest);
            }

            foreach (var item in order.Items)
            {
                var inventory = await _inventoryRepository
                    .GetByProductIdForUpdateAsync(item.ProductId, cancellationToken);

                var currentStock = inventory?.Quantity ?? 0;

                if (currentStock < item.Quantity)
                {
                    throw new AppException(
                        $"Product {item.Product.Name} does not have enough stock.",
                        StatusCodes.Status400BadRequest);
                }
            }

            foreach (var item in order.Items)
            {
                var inventory = await _inventoryRepository
                    .GetByProductIdForUpdateAsync(item.ProductId, cancellationToken);

                if (inventory is null)
                {
                    throw new AppException(
                        $"Inventory of product {item.Product.Name} not found.",
                        StatusCodes.Status400BadRequest);
                }

                var quantityBefore = inventory.Quantity;
                var quantityAfter = quantityBefore - item.Quantity;

                inventory.Quantity = quantityAfter;
                inventory.UpdatedAt = DateTimeOffset.UtcNow;

                await _inventoryRepository.UpdateInventoryAsync(inventory, cancellationToken);

                await _inventoryRepository.AddTransactionAsync(new StockTransaction
                {
                    ProductId = item.ProductId,
                    CreatedBy = userId,
                    TransactionType = StockTransactionTypes.Export,
                    Quantity = item.Quantity,
                    QuantityBefore = quantityBefore,
                    QuantityAfter = quantityAfter,
                    ReferenceType = ReferenceTypes.SalesOrder,
                    ReferenceId = order.Id,
                    Reason = $"Confirm sales order {order.OrderNumber}"
                }, cancellationToken);
            }

            order.Status = OrderStatuses.Confirmed;
            order.ConfirmedAt = DateTimeOffset.UtcNow;
            order.UpdatedAt = DateTimeOffset.UtcNow;
            order.UpdatedBy = userId;

            await _salesOrderRepository.SaveChangesAsync(cancellationToken);
            // test transaction 
            // throw new Exception("Demo rollback");
            await transaction.CommitAsync(cancellationToken);

            return _mapper.Map<SalesOrderResponse>(order);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }


    public async Task<SalesOrderResponse> CancelAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var order = await _salesOrderRepository.GetByIdAsync(id, cancellationToken);

        if (order is null)
        {
            throw new AppException("Sales order not found.", StatusCodes.Status404NotFound);
        }

        if (order.Status == OrderStatuses.Confirmed)
        {
            throw new AppException("Confirmed sales order cannot be cancelled.", StatusCodes.Status400BadRequest);
        }

        if (order.Status == OrderStatuses.Cancelled)
        {
            throw new AppException("Sales order is already cancelled.", StatusCodes.Status400BadRequest);
        }

        order.Status = OrderStatuses.Cancelled;
        order.CancelledAt = DateTimeOffset.UtcNow;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.UpdatedBy = userId;

        await _salesOrderRepository.SaveChangesAsync(cancellationToken);

        return _mapper.Map<SalesOrderResponse>(order);
    }
    public async Task<SalesOrderPaymentResponse> CreatePaymentAsync(
        Guid salesOrderId,
        Guid userId,
        CreateSalesOrderPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        await _paymentValidator.ValidateAndThrowAsync(request, cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var order = await _salesOrderRepository.GetByIdForUpdateAsync(
            salesOrderId,
            cancellationToken);


            if (order is null)
            {
                throw new AppException("Sales order not found.", StatusCodes.Status404NotFound);
            }
            if (order.Status != OrderStatuses.Confirmed)
            {
                throw new AppException(
                    "Only confirmed sales orders can receive payments.",
                    StatusCodes.Status409Conflict);
            }

            var paidAmount = order.Payments.Sum(x => x.Amount);
            var newPaidAmount = paidAmount + request.Amount;

            if (newPaidAmount > order.TotalAmount)
            {
                throw new AppException(
                    "Total paid amount cannot exceed sales order total amount.",
                    StatusCodes.Status400BadRequest);
            }

            var payment = new Payment
            {
                SalesOrderId = order.Id,
                PurchaseOrderId = null,
                CreatedBy = userId,
                Amount = request.Amount,
                PaymentMethod = request.PaymentMethod.Trim().ToUpperInvariant(),
                ReferenceNumber = string.IsNullOrWhiteSpace(request.ReferenceNumber)
                    ? null
                    : request.ReferenceNumber.Trim(),
                Note = string.IsNullOrWhiteSpace(request.Note)
                    ? null
                    : request.Note.Trim(),
                PaidAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await _salesOrderRepository.AddPaymentAsync(payment, cancellationToken);

            order.PaymentStatus = CalculatePaymentStatus(newPaidAmount, order.TotalAmount);
            order.UpdatedAt = DateTimeOffset.UtcNow;
            order.UpdatedBy = userId;

            await _salesOrderRepository.SaveChangesAsync(cancellationToken);
            //test case test transaction
            //throw new Exception("Demo rollback");
            await transaction.CommitAsync(cancellationToken);

            return new SalesOrderPaymentResponse
            {
                Id = payment.Id,
                SalesOrderId = order.Id,
                Amount = payment.Amount,
                PaymentMethod = payment.PaymentMethod,
                ReferenceNumber = payment.ReferenceNumber,
                Note = payment.Note,
                PaidAt = payment.PaidAt,
                CreatedAt = payment.CreatedAt
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
    public async Task<List<SalesOrderPaymentResponse>> GetPaymentsAsync(
        Guid salesOrderId,
        CancellationToken cancellationToken = default)
    {
        var orderExists = await _salesOrderRepository.ExistsAsync(
            salesOrderId,
            cancellationToken);

        if (!orderExists)
        {
            throw new AppException("Sales order not found.", StatusCodes.Status404NotFound);
        }

        var payments = await _salesOrderRepository.GetPaymentsBySalesOrderIdAsync(
            salesOrderId,
            cancellationToken);

        return payments
            .Select(x => new SalesOrderPaymentResponse
            {
                Id = x.Id,
                SalesOrderId = x.SalesOrderId!.Value,
                Amount = x.Amount,
                PaymentMethod = x.PaymentMethod,
                ReferenceNumber = x.ReferenceNumber,
                Note = x.Note,
                PaidAt = x.PaidAt,
                CreatedAt = x.CreatedAt
            })
            .ToList();
    }
    private static string CalculatePaymentStatus(decimal paidAmount, decimal totalAmount)
    {
        if (paidAmount <= 0)
        {
            return PaymentStatuses.Unpaid;
        }

        if (paidAmount < totalAmount)
        {
            return PaymentStatuses.Partial;
        }

        return PaymentStatuses.Paid;
    }

    private static string GenerateOrderNumber()
    {
        return $"SO-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}";
    }
}
