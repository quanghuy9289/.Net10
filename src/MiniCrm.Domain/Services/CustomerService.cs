using MiniCrm.Domain.Entities;
using MiniCrm.Domain.Common;
using MiniCrm.Domain.Validation;
using MiniCrm.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace MiniCrm.Domain.Services;

public sealed class CustomerService(ICustomerRepository customerRepository, IEnumerable<ICustomerValidator> customerValidators, ILogger<CustomerService> logger) : ICustomerService
{
    private readonly ICustomerRepository _customerRepository = customerRepository;
    private readonly IEnumerable<ICustomerValidator> _customerValidators = customerValidators;


    public async Task<Result<Customer>> GetCustomerByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);
        return customer is null
            ? Result<Customer>.Failure([new ValidationError(nameof(Customer.Id), "Customer not found.")])
            : Result<Customer>.Success(customer);
    }

    public async Task<Result<Customer>> AddCustomerAsync(CustomerRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationErrors = new List<ValidationError>();

        foreach (var validator in _customerValidators)
        {
            var result = validator.ValidateCustomer(request);
            if (!result.IsSuccess)
            {
                validationErrors.AddRange(result.Errors);
            }
        }
        if (validationErrors.Any())
        {
            logger.LogWarning("Validation failed for adding customer: {ValidationErrors}", validationErrors);
            return Result<Customer>.Failure(validationErrors);
        }

        var customer = new Customer
        {
            Name = request.Name,
            Email = request.Email,            
        };

        var isAdded = await _customerRepository.AddAsync(customer, cancellationToken);
        if (!isAdded)
        {
            logger.LogWarning("Failed to add customer: {CustomerId}", customer.Id);
            return Result<Customer>.Failure([new ValidationError(nameof(Customer.Id), "Customer already exists.")]);
        }

        return Result<Customer>.Success(customer);
    }

    public async Task<Result<Customer>> UpdateCustomerAsync(CustomerRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationErrors = new List<ValidationError>();

        foreach (var validator in _customerValidators)
        {
            var result = validator.ValidateCustomer(request);
            if (!result.IsSuccess)
            {
                validationErrors.AddRange(result.Errors);
            }
        }
        if (validationErrors.Any())
        {
            return Result<Customer>.Failure(validationErrors);
        }

        var existingCustomer = await GetCustomerByIdAsync(request.Id, cancellationToken);
        if (!existingCustomer.IsSuccess || existingCustomer.Value is null)
        {
            return Result<Customer>.Failure([new ValidationError(nameof(Customer.Id), "Customer not found.")]);
        }

        var customer = new Customer
        {
            Id = existingCustomer.Value.Id,
            Name = request.Name,
            Email = request.Email,
            CreatedAt = existingCustomer.Value.CreatedAt,
            UpdatedAt = DateTimeOffset.UtcNow,
            IsActive = existingCustomer.Value.IsActive,
        };

        customer.AddContacts([.. existingCustomer.Value.Contacts]);

        var isUpdated = await _customerRepository.UpdateAsync(customer, cancellationToken);
        if (!isUpdated)
        {
            return Result<Customer>.Failure([new ValidationError(nameof(Customer.Id), "Customer not found.")]);
        }

        return Result<Customer>.Success(customer);
    }

    public async Task<Result<bool>> DeleteCustomerAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Customer ID must be a positive number.");
        }

        bool isDeleted = await _customerRepository.DeleteAsync(id, cancellationToken);
        if (!isDeleted)
        {
            return Result<bool>.Failure([new ValidationError(nameof(Customer.Id), "Customer not found.")]);
        }

        return Result<bool>.Success(true);
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _customerRepository.GetAllAsync(cancellationToken);
    }

    public Task<int> CountCustomerAsync(CancellationToken cancellationToken)
    {
        return _customerRepository.CountAsync(cancellationToken);
    }
}

