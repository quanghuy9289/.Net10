using System.Net;
using Microsoft.EntityFrameworkCore;
using MiniCrm.Api.Contracts;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure.Persistence;

[Collection(SqlServerCollection.Name)]
public sealed class ConcurrencyTests(MiniCrmApiFactory factory)
{
    // xUnit v3: dùng TestContext.Current.CancellationToken
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Two_contexts_editing_same_row_second_save_throws()
    {
        var id = await SeedCustomerAsync();

        using var scope1 = factory.Services.CreateScope();
        using var scope2 = factory.Services.CreateScope();
        var db1 = scope1.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
        var db2 = scope2.ServiceProvider.GetRequiredService<MiniCrmDbContext>();

        var c1 = await db1.Customers.SingleAsync(c => c.Id == id, Ct);
        var c2 = await db2.Customers.SingleAsync(c => c.Id == id, Ct);

        c1.Rename("Người A");
        await db1.SaveChangesAsync(Ct);          // OK, rowversion trong DB tăng

        c2.Rename("Người B");
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync(Ct));
    }

    //[Fact(Skip = "API read data in memory, so this test is not valid")]
    [Fact]
    public async Task Put_with_stale_rowversion_returns_409()
    {
        var id = await SeedCustomerAsync();
        var client = factory.CreateClient();

        var original = await client.GetFromJsonAsync<CustomerResponse>($"/api/customers/{id}", Ct);
        Assert.NotNull(original);

        var first = await client.PutAsJsonAsync($"/api/customers/{id}",
            new UpdateCustomerRequest{ Name = "A", Email = original.Email, RowVersion = original.RowVersion }, Ct);
        var second = await client.PutAsJsonAsync($"/api/customers/{id}",
            new UpdateCustomerRequest{ Name = "B", Email = original.Email, RowVersion = original.RowVersion }, Ct); // rowversion cũ

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    private async Task<int> SeedCustomerAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
        var customer = new Customer {
            Name="Test",
            Email=$"{Guid.NewGuid():N}@test.com"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(Ct);
        return customer.Id;
    }
}