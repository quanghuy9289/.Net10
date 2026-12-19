using System.Net;
using Microsoft.AspNetCore.Mvc;
using MiniCrm.Api.Contracts;

public sealed class CustomersApiTests(MiniCrmApiFactory factory) : IClassFixture<MiniCrmApiFactory>
{
    // Id là int IDENTITY → dùng một id hợp lệ với route {id:int} nhưng không tồn tại trong DB
    private const string UnknownCustomerUrl = "/api/customers/999999999";

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(CustomerResponse Customer, string Location)> CreateCustomerAsync(string name, CancellationToken ct)
    {
        var request = new CreateCustomerRequest
        {
            Name = name,
            Email = $"{Guid.NewGuid():N}@test.local"
        };

        var response = await _client.PostAsJsonAsync("/api/customers", request, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var customer = await response.Content.ReadFromJsonAsync<CustomerResponse>(ct);
        Assert.NotNull(customer);
        return (customer!, response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Get_unknown_id_returns_404()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var response = await _client.GetAsync(UnknownCustomerUrl, ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_all_returns_200()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var response = await _client.GetAsync("/api/customers", ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_invalid_route_returns_404()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var response = await _client.GetAsync("/api/customers/invalid-route", ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_valid_customer_returns_201_and_location_header()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var request = new CreateCustomerRequest
        {
            Name = "John Doe",
            Email = $"{Guid.NewGuid():N}@test.local"
        };

        var response = await _client.PostAsJsonAsync("/api/customers", request, ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        // Location header phải trỏ tới resource vừa tạo
        var location = response.Headers.Location!.ToString();
        var getResponse = await _client.GetAsync(location, ct);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Post_invalid_customer_returns_400()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var request = new CreateCustomerRequest
        {
            Name = "", // Invalid: Name is required
            Email = "invalid-email" // Invalid: Not a valid email format
        };

        var response = await _client.PostAsJsonAsync("/api/customers", request, ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_missing_email_returns_400_and_validation_errors()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var request = new CreateCustomerRequest
        {
            Name = "John Doe",
            Email = "" // Invalid: Email is required
        };

        var response = await _client.PostAsJsonAsync("/api/customers", request, ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var validationProblemDetails = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(cancellationToken: ct);
        Assert.NotNull(validationProblemDetails);
        Assert.Contains("email", validationProblemDetails!.Errors.Keys);
    }

    [Fact]
    public async Task Put_valid_update_returns_200_with_updated_customer()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var (created, location) = await CreateCustomerAsync("Jane Doe", ct);

        // Optimistic concurrency: phải gửi RowVersion mà client đã thấy
        var updateRequest = new UpdateCustomerRequest
        {
            Name = "Jane Smith",
            Email = $"{Guid.NewGuid():N}@test.local",
            RowVersion = created.RowVersion
        };

        var updateResponse = await _client.PutAsJsonAsync(location, updateRequest, ct);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<CustomerResponse>(ct);
        Assert.NotNull(updated);
        Assert.Equal("Jane Smith", updated!.Name);
        Assert.Equal(updateRequest.Email, updated.Email);
        Assert.NotEqual(created.RowVersion, updated.RowVersion); // SQL Server sinh RowVersion mới
    }

    [Fact]
    public async Task Put_with_stale_row_version_returns_409()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var (created, location) = await CreateCustomerAsync("Stale Doe", ct);

        var first = new UpdateCustomerRequest
        {
            Name = "First Writer",
            Email = $"{Guid.NewGuid():N}@test.local",
            RowVersion = created.RowVersion
        };
        var firstResponse = await _client.PutAsJsonAsync(location, first, ct);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Gửi lại RowVersion cũ → đã bị người khác cập nhật
        var second = first with { Name = "Second Writer" };
        var secondResponse = await _client.PutAsJsonAsync(location, second, ct);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Put_unknown_id_returns_404()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var updateRequest = new UpdateCustomerRequest
        {
            Name = "Nonexistent Customer",
            Email = $"{Guid.NewGuid():N}@test.local",
            RowVersion = new byte[8] // [Required] → phải có, nếu không sẽ bị 400 trước khi tới 404
        };

        var response = await _client.PutAsJsonAsync(UnknownCustomerUrl, updateRequest, ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_existing_customer_returns_204()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var (_, location) = await CreateCustomerAsync("Mark Doe", ct);

        var deleteResponse = await _client.DeleteAsync(location, ct);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync(location, ct);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_unknown_id_returns_404()
    {
        var ct = TestContext.Current.CancellationToken; // xUnit v3
        var response = await _client.DeleteAsync(UnknownCustomerUrl, ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
