using BackendChallenge.Api.Models.Dtos.Customers;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BackendChallenge.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateCustomerRequest> _createValidator;
    private readonly IValidator<UpdateCustomerRequest> _updateValidator;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        ICustomerRepository customerRepository,
        IMapper mapper,
        IValidator<CreateCustomerRequest> createValidator,
        IValidator<UpdateCustomerRequest> updateValidator,
        ILogger<CustomerService> logger)
    {
        _customerRepository = customerRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<CustomerResponse> CreateAsync(
        Guid? userId,
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRequest = NormalizeRequest(request);

        var codeExists = await _customerRepository.ExistsByCodeAsync(
            normalizedRequest.Code,
            cancellationToken);

        if (codeExists)
        {
            throw new AppException(
                "Customer code already exists.",
                StatusCodes.Status409Conflict);
        }

        if (normalizedRequest.Phone is not null)
        {
            var phoneExists =
                await _customerRepository.ExistsByPhoneAsync(
                    normalizedRequest.Phone,
                    cancellationToken);

            if (phoneExists)
            {
                throw new AppException(
                    "Customer phone already exists.",
                    StatusCodes.Status409Conflict);
            }
        }

        if (normalizedRequest.Email is not null)
        {
            var emailExists =
                await _customerRepository.ExistsByEmailAsync(
                    normalizedRequest.Email,
                    cancellationToken);

            if (emailExists)
            {
                throw new AppException(
                    "Customer email already exists.",
                    StatusCodes.Status409Conflict);
            }
        }

        var customer = _mapper.Map<Customer>(normalizedRequest);
        customer.IsActive = true;
        customer.CreatedAt = DateTimeOffset.UtcNow;
        customer.CreatedBy = userId;

        Customer createdCustomer;

        try
        {
            createdCustomer = await _customerRepository.AddAsync(
                customer,
                cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "Customer code, phone or email already exists.",
                StatusCodes.Status409Conflict);
        }

        _logger.LogInformation(
            "Customer {CustomerId} created by user {UserId} with code {CustomerCode}.",
            createdCustomer.Id,
            userId,
            createdCustomer.Code);

        return _mapper.Map<CustomerResponse>(createdCustomer);
    }
    public async Task<CustomerResponse?> GetByIdAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (customer is null)
        {
            return null;
        }

        return _mapper.Map<CustomerResponse>(customer);
    }
    public async Task<PagedResponse<CustomerResponse>> GetAllAsync(CustomerQueryRequest request, CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (customers, totalItems) = await _customerRepository.GetPagedAsync(
            request.Search,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<CustomerResponse>>(customers);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        if (items.Count == 0)
        {
            return new PagedResponse<CustomerResponse>
            {
                Items = [],
                Page = page,
                Limit = limit,
                TotalItems = totalItems,
                TotalPages = totalPages,
                HasNextPage = false,
                HasPreviousPage = page > 1
            };
        }

        return new PagedResponse<CustomerResponse>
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
    public async Task<CustomerResponse?> UpdateAsync(Guid id, Guid? userId, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        var normalizedRequest = NormalizeRequest(request);

        var codeExists = await _customerRepository.ExistsByCodeAsync(
            normalizedRequest.Code,
            cancellationToken);

        if (codeExists && customer.Code != normalizedRequest.Code)
        {
            throw new AppException(
                "Customer code already exists.",
                StatusCodes.Status409Conflict);
        }

        if (normalizedRequest.Phone is not null)
        {
            var phoneExists = await _customerRepository.ExistsByPhoneAsync(
                normalizedRequest.Phone,
                cancellationToken);

            if (phoneExists && customer.Phone != normalizedRequest.Phone)
            {
                throw new AppException(
                    "Customer phone already exists.",
                    StatusCodes.Status409Conflict);
            }
        }

        if (normalizedRequest.Email is not null)
        {
            var emailExists = await _customerRepository.ExistsByEmailAsync(
                normalizedRequest.Email,
                cancellationToken);

            if (emailExists && customer.Email != normalizedRequest.Email)
            {
                throw new AppException(
                    "Customer email already exists.",
                    StatusCodes.Status409Conflict);
            }
        }

        _mapper.Map(normalizedRequest, customer);
        customer.UpdatedAt = DateTimeOffset.UtcNow;
        customer.UpdatedBy = userId;

        try
        {
            await _customerRepository.UpdateAsync(customer, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "Customer code, phone or email already exists.",
                StatusCodes.Status409Conflict);
        }

        _logger.LogInformation(
            "Customer {CustomerId} updated by user {UserId}.",
            customer.Id,
            userId);

        return _mapper.Map<CustomerResponse>(customer);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid? userId, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return false;
        }

        var hasOrders = await _customerRepository.HasSalesOrdersAsync(id, cancellationToken);
        if (hasOrders)
        {
            throw new AppException(
                "Cannot delete customer because it has related sales orders.",
                StatusCodes.Status409Conflict);
        }

        customer.DeletedBy = userId;
        await _customerRepository.DeleteAsync(customer, cancellationToken);

        _logger.LogInformation(
            "Customer {CustomerId} deleted by user {UserId}.",
            customer.Id,
            userId);

        return true;
    }


    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    }

    private static CreateCustomerRequest NormalizeRequest(CreateCustomerRequest request)
    {
        return new CreateCustomerRequest
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Email = NormalizeNullable(request.Email),
            Phone = NormalizeNullable(request.Phone),
            Address = NormalizeNullable(request.Address)
        };
    }

    private static UpdateCustomerRequest NormalizeRequest(UpdateCustomerRequest request)
    {
        return new UpdateCustomerRequest
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Email = NormalizeNullable(request.Email),
            Phone = NormalizeNullable(request.Phone),
            Address = NormalizeNullable(request.Address),
            IsActive = request.IsActive
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
    }
}
