using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure.Persistence;

[Collection(SqlServerCollection.Name)]
public sealed class AuditTests(MiniCrmApiFactory factory)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Interceptor_sets_CreatedAt_once_and_bumps_UpdatedAt()
    {
        var t0 = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var fakeTime = new FakeTimeProvider(t0);

        using var app = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(fakeTime)));

        int id;
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
            var c = new Customer{ Name = "Audit", Email = $"{Guid.NewGuid():N}@test.com" };
            db.Customers.Add(c);
            await db.SaveChangesAsync(Ct);
            id = c.Id;
        }

        fakeTime.Advance(TimeSpan.FromHours(2));

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
            var c = await db.Customers.SingleAsync(x => x.Id == id, Ct);
            c.Rename("Audit 2");
            await db.SaveChangesAsync(Ct);
        }

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
            var c = await db.Customers.AsNoTracking().SingleAsync(x => x.Id == id, Ct);
            Assert.Equal(t0.UtcDateTime, c.CreatedAt);
            Assert.Equal(t0.AddHours(2).UtcDateTime, c.UpdatedAt);
            Assert.Equal(DateTimeKind.Utc, c.CreatedAt.Kind); // UtcDateTimeConverter gắn lại Kind khi đọc
            Assert.Equal(DateTimeKind.Utc, c.UpdatedAt!.Value.Kind);
        }
    }
}