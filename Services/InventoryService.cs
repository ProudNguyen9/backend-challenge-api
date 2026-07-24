using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Inventory;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BackendChallenge.Api.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IValidator<InventoryImportRequest> _importValidator;
    private readonly IValidator<InventoryExportRequest> _exportValidator;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IValidator<InventoryImportRequest> importValidator,
        IValidator<InventoryExportRequest> exportValidator,
        ILogger<InventoryService> logger)
    {
        _inventoryRepository = inventoryRepository;
        _importValidator = importValidator;
        _exportValidator = exportValidator;
        _logger = logger;
    }

    public async Task<InventoryResponse> ImportAsync(
        Guid userId,
        InventoryImportRequest request,
        CancellationToken cancellationToken = default)
    {
        await _importValidator.ValidateAndThrowAsync(request, cancellationToken);

        var productExists = await _inventoryRepository.ProductExistsAsync(request.ProductId, cancellationToken);
        if (!productExists)
        {
            throw new AppException("Product not found.", StatusCodes.Status404NotFound);
        }

        try
        {
            return await ImportInternalAsync(userId, request, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _logger.LogWarning(
                ex,
                "Inventory import concurrency conflict detected for product {ProductId} by user {UserId}. Retrying as quantity update.",
                request.ProductId,
                userId);

            _inventoryRepository.ClearTrackedChanges();
            return await RetryImportAfterUniqueConflictAsync(userId, request, cancellationToken);
        }
    }

    private async Task<InventoryResponse> ImportInternalAsync(
        Guid userId,
        InventoryImportRequest request,
        CancellationToken cancellationToken)
    {
        var inventory = await _inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        var quantityBefore = inventory?.Quantity ?? 0;
        var quantityAfter = quantityBefore + request.Quantity;

        await ApplyImportAsync(
            inventory,
            userId,
            request,
            quantityBefore,
            quantityAfter,
            cancellationToken);

        _logger.LogInformation(
            "Inventory imported for product {ProductId} by user {UserId}. QuantityBefore={QuantityBefore}, Quantity={Quantity}, QuantityAfter={QuantityAfter}.",
            request.ProductId,
            userId,
            quantityBefore,
            request.Quantity,
            quantityAfter);

        return new InventoryResponse
        {
            ProductId = request.ProductId,
            Quantity = quantityAfter,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    private async Task<InventoryResponse> RetryImportAfterUniqueConflictAsync(
        Guid userId,
        InventoryImportRequest request,
        CancellationToken cancellationToken)
    {
        var inventory = await _inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
        {
            throw new AppException(
                "Inventory import failed due to a concurrency conflict. Please retry.",
                StatusCodes.Status409Conflict);
        }

        var quantityBefore = inventory.Quantity;
        var quantityAfter = quantityBefore + request.Quantity;

        await ApplyImportAsync(
            inventory,
            userId,
            request,
            quantityBefore,
            quantityAfter,
            cancellationToken);

        _logger.LogInformation(
            "Inventory import retry completed for product {ProductId} by user {UserId}. QuantityBefore={QuantityBefore}, Quantity={Quantity}, QuantityAfter={QuantityAfter}.",
            request.ProductId,
            userId,
            quantityBefore,
            request.Quantity,
            quantityAfter);

        return new InventoryResponse
        {
            ProductId = inventory.ProductId,
            Quantity = inventory.Quantity,
            UpdatedAt = inventory.UpdatedAt
        };
    }

    private async Task ApplyImportAsync(
        Inventory? inventory,
        Guid userId,
        InventoryImportRequest request,
        decimal quantityBefore,
        decimal quantityAfter,
        CancellationToken cancellationToken)
    {
        if (inventory is null)
        {
            inventory = new Inventory
            {
                ProductId = request.ProductId,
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
            ProductId = request.ProductId,
            CreatedBy = userId,
            TransactionType = StockTransactionTypes.Import,
            Quantity = request.Quantity,
            QuantityBefore = quantityBefore,
            QuantityAfter = quantityAfter,
            Reason = request.Reason?.Trim() ?? "Import stock"
        }, cancellationToken);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<InventoryResponse> ExportAsync(
     Guid userId,
     InventoryExportRequest request,
     CancellationToken cancellationToken = default)
    {
        await _exportValidator.ValidateAndThrowAsync(request, cancellationToken);

        var productExists = await _inventoryRepository.ProductExistsAsync(request.ProductId, cancellationToken);
        if (!productExists)
        {
            throw new AppException("Product not found.", StatusCodes.Status404NotFound);
        }

        var inventory = await _inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (inventory is null)
        {
            throw new AppException("Inventory not found.", StatusCodes.Status404NotFound);
        }

        if (request.Quantity > inventory.Quantity)
        {
            throw new AppException("Export quantity cannot exceed current stock.", StatusCodes.Status400BadRequest);
        }

        var quantityBefore = inventory.Quantity;
        var quantityAfter = quantityBefore - request.Quantity;

        inventory.Quantity = quantityAfter;
        inventory.UpdatedAt = DateTimeOffset.UtcNow;

        await _inventoryRepository.UpdateInventoryAsync(inventory, cancellationToken);

        await _inventoryRepository.AddTransactionAsync(new StockTransaction
        {
            ProductId = request.ProductId,
            CreatedBy = userId,
            TransactionType = StockTransactionTypes.Export,
            Quantity = request.Quantity,
            QuantityBefore = quantityBefore,
            QuantityAfter = quantityAfter,
            Reason = request.Reason?.Trim() ?? "Export stock"
        }, cancellationToken);

        try
        {
            await _inventoryRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Database error while exporting inventory for product {ProductId} by user {UserId}.",
                request.ProductId,
                userId);

            throw new AppException(
                "Failed to export inventory due to a database error.",
                StatusCodes.Status500InternalServerError);
        }

        _logger.LogInformation(
            "Inventory exported for product {ProductId} by user {UserId}. QuantityBefore={QuantityBefore}, Quantity={Quantity}, QuantityAfter={QuantityAfter}.",
            request.ProductId,
            userId,
            quantityBefore,
            request.Quantity,
            quantityAfter);

        return new InventoryResponse
        {
            ProductId = inventory.ProductId,
            Quantity = inventory.Quantity,
            UpdatedAt = inventory.UpdatedAt
        };
    }

    public async Task<InventoryResponse?> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var productExists = await _inventoryRepository.ProductExistsAsync(productId, cancellationToken);
        if (!productExists)
        {
            throw new AppException("Product not found.", StatusCodes.Status404NotFound);
        }

        var inventory = await _inventoryRepository.GetByProductIdAsync(productId, cancellationToken);
        if (inventory is null)
        {
            return new InventoryResponse
            {
                ProductId = productId,
                Quantity = 0,
                UpdatedAt = DateTimeOffset.UtcNow
            };
        }

        return new InventoryResponse
        {
            ProductId = inventory.ProductId,
            Quantity = inventory.Quantity,
            UpdatedAt = inventory.UpdatedAt
        };
    }

    public async Task<PagedResponse<StockTransactionResponse>> GetTransactionsAsync(
        StockTransactionQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);
        var transactionType = NormalizeTransactionType(request.TransactionType);

        var (transactions, totalItems) = await _inventoryRepository.GetTransactionsAsync(
            request.ProductId,
            transactionType,
            request.FromDate,
            request.ToDate,
            page,
            limit,
            cancellationToken);

        var items = transactions.Select(x => new StockTransactionResponse
        {
            Id = x.Id,
            ProductId = x.ProductId,
            TransactionType = x.TransactionType,
            Quantity = x.Quantity,
            QuantityBefore = x.QuantityBefore,
            QuantityAfter = x.QuantityAfter,
            Reason = x.Reason,
            CreatedAt = x.CreatedAt
        }).ToList();

        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<StockTransactionResponse>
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

    private static string? NormalizeTransactionType(string? transactionType)
    {
        if (string.IsNullOrWhiteSpace(transactionType))
        {
            return null;
        }

        var normalizedType = transactionType.Trim().ToUpperInvariant();
        if (!StockTransactionTypes.All.Contains(normalizedType))
        {
            throw new AppException(
                "Transaction type is invalid.",
                StatusCodes.Status400BadRequest);
        }

        return normalizedType;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
    }
}
