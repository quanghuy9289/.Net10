using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MiniCrm.Infrastructure.Persistence;

// Mọi test class dùng SQL Server thật phải gắn [Collection(SqlServerCollection.Name)]:
// cả collection dùng chung MỘT MiniCrmApiFactory → MigrateAsync chỉ chạy một lần,
// và các class trong collection chạy tuần tự nên không đua nhau tạo/migrate DB.
[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<MiniCrmApiFactory>
{
    public const string Name = "SqlServer";
}

public sealed class MiniCrmApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // Set the environment to "Testing" for integration tests

        builder.UseSetting("ConnectionStrings:MiniCrm", "Server=localhost;Database=MiniCrm_Tests;Trusted_Connection=True;TrustServerCertificate=True");
        // builder.ConfigureTestServices(services =>
        // {
        //     // Additional service configuration for testing can be done here
        //     services.RemoveAll<ICustomerRepository>();
        //     services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>(); // Use an in-memory repository for testing
        // });
    }

    public async ValueTask InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }
}

