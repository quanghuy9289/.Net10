using MiniCrm.Domain.Entities;

namespace MiniCrm.Domain.Abstractions;

public interface ICustomerRepository
{
    public Guid InstanceId { get; }

    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> AddAsync(Customer customer, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Customer customer, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken);
    Task<int> CountAsync(CancellationToken cancellationToken);
    Task<List<Customer>> SearchAsync(string keyword, CancellationToken cancellationToken);
}