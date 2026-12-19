using Microsoft.EntityFrameworkCore;
using MiniCrm.Domain.Abstractions;
using MiniCrm.Domain.Entities;

namespace MiniCrm.Infrastructure.Persistence;

public sealed class EfCustomerRepository(MiniCrmDbContext db) : ICustomerRepository
{
    public Guid InstanceId { get; } = Guid.NewGuid();

    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => db.Customers
            .AsNoTracking()
            .Include(c => c.Contacts)
            .Include(c => c.Notes)
            .AsSplitQuery() // tránh cartesian explosion khi Include 2 collection
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<bool> AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        // Id do SQL Server sinh (IDENTITY); customer đã có Id nghĩa là đã tồn tại → false
        if (customer.Id != 0)
            return false;

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken); // EF gán lại customer.Id sau khi INSERT
        return true;
    }

    public async Task<bool> UpdateAsync(Customer customer, CancellationToken cancellationToken)
    {
        // caller có thể truyền vào object mới (detached) → load bản tracked rồi copy giá trị,
        // tránh db.Update() ghi đè RowVersion/CreatedAt bằng giá trị rỗng.
        var existing = await db.Customers.SingleOrDefaultAsync(c => c.Id == customer.Id, cancellationToken);
        if (existing is null)
            return false;

        existing.Rename(customer.Name);
        existing.ChangeEmail(customer.Email);
        existing.IsActive = customer.IsActive;

        await db.SaveChangesAsync(cancellationToken); // AuditInterceptor tự set UpdatedAt
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
        => await db.Customers
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0; // Contacts/Notes bị xoá theo cascade ở DB

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken)
        => await db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken)
        => db.Customers.CountAsync(cancellationToken);

    // proc return entity
    public Task<List<Customer>> SearchAsync(string keyword, CancellationToken cancellationToken)
        => db.Customers
            .FromSql($"EXEC dbo.usp_SearchCustomers @Keyword = {keyword}")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public Task<List<CustomerPerMonthRow>> GetCustomersPerMonthAsync(CancellationToken cancellationToken)
        => db.Database
            .SqlQuery<CustomerPerMonthRow>($"EXEC dbo.usp_CustomersPerMonth")
            .ToListAsync(cancellationToken);
}
