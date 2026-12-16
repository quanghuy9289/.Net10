using System.Collections.Concurrent;
using MiniCrm.Domain.Entities;

namespace MiniCrm.Domain.Repository;

public class InMemoryStore
{
    private readonly ConcurrentDictionary<Type, object> _store = new();
    private int _lastCustomerId; // giả lập IDENTITY của SQL Server

    public InMemoryStore()
    {
        // Initialize the store with empty dictionaries for each entity type
        _store[typeof(Customer)] = new ConcurrentDictionary<int, Customer>();
    }

    public ConcurrentDictionary<int, T> GetStore<T>() where T : class
    {
        if (_store.TryGetValue(typeof(T), out var store))
        {
            return (ConcurrentDictionary<int, T>)store;
        }
        throw new InvalidOperationException($"No store found for type {typeof(T).Name}");
    }

    public int NextCustomerId() => Interlocked.Increment(ref _lastCustomerId);
}
