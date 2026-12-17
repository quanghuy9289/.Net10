using System.Diagnostics;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure;
using MiniCrm.Infrastructure.Persistence;

[Collection(SqlServerCollection.Name)]
public sealed class BulkUpdateTests(MiniCrmApiFactory factory, ITestOutputHelper output)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Compare_load_and_modify_vs_bulk()
    {
        var domainA = $"a{Guid.NewGuid():N}.com";
        var domainB = $"b{Guid.NewGuid():N}.com";
        await SeedAsync(domainA, 10);
        await SeedAsync(domainB, 10);

        using var scope = factory.Services.CreateScope();
        var commands = scope.ServiceProvider.GetRequiredService<CustomerCommands>();

        var sw = Stopwatch.StartNew();
        var a = await commands.DeactivateByDomain_LoadAndModifyAsync(domainA, Ct);
        output.WriteLine($"Load+modify: {a} rows, {sw.ElapsedMilliseconds} ms");

        sw.Restart();
        var b = await commands.DeactivateByDomain_BulkAsync(domainB, Ct);
        output.WriteLine($"Bulk:        {b} rows, {sw.ElapsedMilliseconds} ms");

        Assert.Equal(10, a);
        Assert.Equal(10, b);
    }

    private async Task SeedAsync(string domain, int count)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
        db.Customers.AddRange(Enumerable.Range(1, count)
            .Select(i => new Customer{ Name = $"C{i}", Email = $"c{i}@{domain}" }));
        await db.SaveChangesAsync(Ct);
    }
}