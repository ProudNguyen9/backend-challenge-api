using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Dtos.Suppliers;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Validators.Suppliers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SuppliersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly CreateSupplierRequestValidator _createValidator;
    private readonly UpdateSupplierRequestValidator _updateValidator;

    public SuppliersController(AppDbContext context)
    {
        _context = context;
        _createValidator = new CreateSupplierRequestValidator();
        _updateValidator = new UpdateSupplierRequestValidator();
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Create(
        CreateSupplierRequest request)
    {
        var validationResult = await _createValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                "Validation failed.",
                validationResult.Errors.Select(x => x.ErrorMessage)));
        }

        var codeExists = await _context.Suppliers
            .AnyAsync(x => x.Code == request.Code);
        if (codeExists)
        {
            return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                "Supplier code already exists."));
        }

        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            var phoneExists = await _context.Suppliers
                .AnyAsync(x => x.Phone == request.Phone);
            if (phoneExists)
            {
                return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                    "Supplier phone already exists."));
            }
        }

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();

        var response = MapToResponse(supplier);

        return CreatedAtAction(
            nameof(GetById),
            new { id = supplier.Id },
            ApiResponse<SupplierResponse>.SuccessResponse(
                response,
                "Supplier created successfully."));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<SupplierResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IEnumerable<SupplierResponse>>>> GetAll()
    {
        var suppliers = await _context.Suppliers
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => MapToResponse(x))
            .ToListAsync();

        return Ok(ApiResponse<IEnumerable<SupplierResponse>>.SuccessResponse(suppliers));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> GetById(Guid id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (supplier is null)
        {
            return NotFound(ApiResponse<SupplierResponse>.ErrorResponse(
                "Supplier not found."));
        }

        return Ok(ApiResponse<SupplierResponse>.SuccessResponse(MapToResponse(supplier)));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<SupplierResponse>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SupplierResponse>>> Update(
        Guid id,
        UpdateSupplierRequest request)
    {
        var validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                "Validation failed.",
                validationResult.Errors.Select(x => x.ErrorMessage)));
        }

        var supplier = await _context.Suppliers.FirstOrDefaultAsync(x => x.Id == id);
        if (supplier is null)
        {
            return NotFound(ApiResponse<SupplierResponse>.ErrorResponse(
                "Supplier not found."));
        }

        var codeExists = await _context.Suppliers
            .AnyAsync(x => x.Code == request.Code && x.Id != id);
        if (codeExists)
        {
            return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                "Supplier code already exists."));
        }

        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            var phoneExists = await _context.Suppliers
                .AnyAsync(x => x.Phone == request.Phone && x.Id != id);
            if (phoneExists)
            {
                return BadRequest(ApiResponse<SupplierResponse>.ErrorResponse(
                    "Supplier phone already exists."));
            }
        }

        supplier.Code = request.Code.Trim();
        supplier.Name = request.Name.Trim();
        supplier.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        supplier.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        supplier.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        supplier.IsActive = request.IsActive;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(ApiResponse<SupplierResponse>.SuccessResponse(
            MapToResponse(supplier),
            "Supplier updated successfully."));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(x => x.Id == id);
        if (supplier is null)
        {
            return NotFound(ApiResponse<object>.ErrorResponse("Supplier not found."));
        }

        var hasOrders = await _context.PurchaseOrders.AnyAsync(x => x.SupplierId == id);
        if (hasOrders)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Cannot delete supplier because it has related purchase orders."));
        }

        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(
            null,
            "Supplier deleted successfully."));
    }

    private static SupplierResponse MapToResponse(Supplier supplier)
    {
        return new SupplierResponse
        {
            Id = supplier.Id,
            Code = supplier.Code,
            Name = supplier.Name,
            Email = supplier.Email,
            Phone = supplier.Phone,
            Address = supplier.Address,
            IsActive = supplier.IsActive,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt
        };
    }
}
