using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MiniCrm.Domain.Abstractions;

namespace MiniCrm.Infrastructure.Interceptors;

public sealed class AuditInterceptor(TimeProvider time) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? db)
    {
        if (db is null) return;

        var now = time.GetUtcNow().UtcDateTime;

        // Entries<T>() tự gọi DetectChanges → state Modified đã chính xác ở đây
        foreach (var entry in db.ChangeTracker.Entries<IAuditable>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Property(nameof(IAuditable.CreatedAt)).CurrentValue = new DateTimeOffset(now);
                    entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = new DateTimeOffset(now);
                    break;

                case EntityState.Modified:
                    // Chặn bẫy db.Update(...) ghi đè CreatedAt thành default
                    entry.Property(nameof(IAuditable.CreatedAt)).IsModified = false;
                    entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = new DateTimeOffset(now);
                    break;
            }
        }
    }
}