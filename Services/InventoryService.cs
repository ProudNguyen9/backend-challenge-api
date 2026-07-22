using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Inventory;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;

namespace BackendChallenge.Api.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IValidator<InventoryImportRequest> _importValidator;
    private readonly IValidator<InventoryExportRequest> _exportValidator;
    public InventoryService(IInventoryRepository inventoryRepository, IValidator<InventoryImportRequest> importValidator,
        IValidator<InventoryExportRequest> exportValidator)
    {
        _inventoryRepository = inventoryRepository;
        _importValidator = importValidator;
        _exportValidator = exportValidator;
    }

    public async Task<InventoryResponse> ImportAsync(
        InventoryImportRequest request,
        CancellationToken cancellationToken = default)
    {
        await _importValidator.ValidateAndThrowAsync(request, cancellationToken);

        var productExists = await _inventoryRepository.ProductExistsAsync(request.ProductId, cancellationToken);
        if (!productExists)
        {
            throw new AppException("Product not found.", StatusCodes.Status404NotFound);
        }

        var inventory = await _inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        var quantityBefore = inventory?.Quantity ?? 0;
        var quantityAfter = quantityBefore + request.Quantity;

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
            CreatedBy = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            TransactionType = StockTransactionTypes.Import,
            Quantity = request.Quantity,
            QuantityBefore = quantityBefore,
            QuantityAfter = quantityAfter,
            Reason = request.Reason?.Trim() ?? "Import stock"
        }, cancellationToken);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);

        return new InventoryResponse
        {
            ProductId = inventory.ProductId,
            Quantity = inventory.Quantity,
            UpdatedAt = inventory.UpdatedAt
        };
    }

    public async Task<InventoryResponse> ExportAsync(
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
            CreatedBy = new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            TransactionType = StockTransactionTypes.Export,
            Quantity = request.Quantity,
            QuantityBefore = quantityBefore,
            QuantityAfter = quantityAfter,
            Reason = request.Reason?.Trim() ?? "Export stock"
        }, cancellationToken);

        await _inventoryRepository.SaveChangesAsync(cancellationToken);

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

    public async Task<List<StockTransactionResponse>> GetTransactionsAsync(
        CancellationToken cancellationToken = default)
    {
        var transactions = await _inventoryRepository.GetTransactionsAsync(cancellationToken);

        return transactions.Select(x => new StockTransactionResponse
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
    }
}
