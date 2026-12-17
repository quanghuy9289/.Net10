using Microsoft.EntityFrameworkCore;
using MiniCrm.Domain.Common;
using MiniCrm.Domain.Entities;
using MiniCrm.Domain.Validation;
using MiniCrm.Infrastructure.Persistence;

namespace MiniCrm.Infrastructure;

public sealed class CustomerCommands(MiniCrmDbContext db, TimeProvider time)
{
    public async Task<Result<Customer>> UpdateAsync(int id, string name, string email, byte[] rowVersion, CancellationToken cancellationToken = default)
    {
        var customer = await db.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (customer is null)
        {
            return Result<Customer>.Failure(CustomerErrors.NotFound(id));
        }

        // important: set OriginalValue (value that client saw) for RowVersion to enable concurrency check
        // not customer.RowVersion = rowVersion; because that will set the current value to the original value, which is not what we want.
        db.Entry(customer).Property(c => c.RowVersion).OriginalValue = rowVersion;

        customer.Rename(name);
        customer.ChangeEmail(email);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<Customer>.Success(customer);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // nếu rowVersion trong db khác với rowVersion mà client gửi lên → throw DbUpdateConcurrencyException
            var dbValues = await ex.Entries.Single().GetDatabaseValuesAsync(cancellationToken);
            return Result<Customer>.Failure(
                dbValues is null ? CustomerErrors.NotFound(id) // customer was deleted by another user
                                 : CustomerErrors.Conflict()); // customer was updated by another user => database wins
        }
    }

    public async Task<Result<int>> MergeAsync(int sourceId, int targetId, CancellationToken ct)
    {
        if (sourceId == targetId)
            return Result<int>.Failure(CustomerErrors.MergeIntoSelf(sourceId));

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var source = await db.Customers.SingleOrDefaultAsync(c => c.Id == sourceId, ct);
            var targetExists = await db.Customers.AnyAsync(c => c.Id == targetId, ct);
            if (source is null || !targetExists)
                return Result<int>.Failure(CustomerErrors.NotFound(sourceId)); // tx dispose → rollback (chưa ghi gì)

            // ExecuteUpdate chạy NGAY, nhưng vẫn nằm trong tx đang mở
            var movedContacts = await db.Contacts
                .Where(x => x.CustomerId == sourceId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.CustomerId, targetId), ct);

            var movedNotes = await db.Notes
                .Where(x => x.CustomerId == sourceId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.CustomerId, targetId), ct);

            source.Deactivate();
            // false → giữ state Modified trong tracker, nếu commit lỗi thì rollback → UpdatedAt vẫn được set lại khi re-activate           
            await db.SaveChangesAsync(acceptAllChangesOnSuccess: false, cancellationToken: ct);

            // THÍ NGHIỆM: bỏ comment → kiểm tra DB, contact phải VẪN thuộc source
            // throw new InvalidOperationException("Giả lập lỗi trước commit");

            await tx.CommitAsync(ct);
            db.ChangeTracker.AcceptAllChanges(); // vì SaveChangesAsync(acceptAllChangesOnSuccess: false) → state vẫn Modified, nếu không AcceptAllChanges thì tracker vẫn giữ state Modified → UpdatedAt sẽ bị set lại khi re-activate

            return Result<int>.Success(movedContacts + movedNotes);
        });
    }

    // Cách A: SELECT kéo hết về, sửa trong bộ nhớ, UPDATE theo batch.
    // Interceptor CHẠY → UpdatedAt tự được set.
    public async Task<int> DeactivateByDomain_LoadAndModifyAsync(string domain, CancellationToken ct)
    {
        var suffix = "@" + domain;
        var customers = await db.Customers
            .Where(c => c.IsActive && c.Email.EndsWith(suffix))
            .ToListAsync(ct);

        foreach (var c in customers) c.Deactivate();
        return await db.SaveChangesAsync(ct);
    }

    // Cách B: đúng 1 câu UPDATE ... WHERE.
    // Interceptor KHÔNG chạy → phải tự set UpdatedAt.
    public Task<int> DeactivateByDomain_BulkAsync(string domain, CancellationToken ct)
    {
        var suffix = "@" + domain;
        var now = time.GetUtcNow().UtcDateTime;

        return db.Customers
            .Where(c => c.IsActive && c.Email.EndsWith(suffix))
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.IsActive, false), ct);
                //.SetProperty(c => c.UpdatedAt, now), ct);
    }
}