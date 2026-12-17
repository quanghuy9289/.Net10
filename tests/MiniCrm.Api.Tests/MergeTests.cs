using System.Net;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure.Persistence;

[Collection(SqlServerCollection.Name)]
public sealed class MergeTests(MiniCrmApiFactory factory)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Merge_into_self_returns_400()
    {
        var id = await SeedCustomerAsync();
        var client = factory.CreateClient();

        var response = await client.PostAsync($"/api/customers/{id}/merge-into/{id}", null, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Merge_with_unknown_source_returns_404()
    {
        var targetId = await SeedCustomerAsync();
        var client = factory.CreateClient();

        var response = await client.PostAsync($"/api/customers/{int.MaxValue}/merge-into/{targetId}", null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<int> SeedCustomerAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
        var customer = new Customer { Name = "Merge", Email = $"{Guid.NewGuid():N}@test.com" };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(Ct);
        return customer.Id;
    }
}
