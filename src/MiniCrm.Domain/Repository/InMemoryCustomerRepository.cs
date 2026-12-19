using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using MiniCrm.Domain.Abstractions;
using MiniCrm.Domain.Entities;
using MiniCrm.Domain.Validation;

namespace MiniCrm.Domain.Repository;

public sealed class InMemoryCustomerRepository : ICustomerRepository
{
    public Guid InstanceId { get; } = Guid.NewGuid(); // unique identifier for this instance of the repository
    private readonly InMemoryStore _store;
    private readonly ConcurrentDictionary<int, Customer> _customers;

    public InMemoryCustomerRepository(InMemoryStore store)
    {
        // Initialize the customer store
        _store = store;
        _customers = store.GetStore<Customer>();
    }

    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_customers.TryGetValue(id, out var customer) ? customer : null);
    }

    public Task<bool> AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        if (customer.Id == 0)
        {
            customer.Id = _store.NextCustomerId(); // giống IDENTITY: chưa có Id thì cấp số mới
        }
        return Task.FromResult(_customers.TryAdd(customer.Id, customer));
    }

    public Task<bool> UpdateAsync(Customer customer, CancellationToken cancellationToken)
    {
        if (!_customers.TryGetValue(customer.Id, out var existing))
        {
            return Task.FromResult(false);
        }
        return Task.FromResult(_customers.TryUpdate(customer.Id, customer, existing));
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_customers.TryRemove(id, out _));
    }

    public Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Customer>>([.. _customers.Values]);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken)
    {
        return Task.Delay(3000, cancellationToken).ContinueWith(_ => _customers.Count);
    }

    public Task<List<Customer>> SearchAsync(string keyword, CancellationToken cancellationToken)
    {
        var results = _customers.Values
            .Where(c => c.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Task.FromResult(results);
    }
}