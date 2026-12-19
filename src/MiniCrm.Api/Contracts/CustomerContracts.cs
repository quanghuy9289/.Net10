using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MiniCrm.Api.Helper;
using MiniCrm.Domain.Entities;

namespace MiniCrm.Api.Contracts;

public sealed record CreateCustomerRequest
{
    [Required, StringLength(200)]
    public string Name {get; init;} = string.Empty;

    [Required, EmailAddress]
    public string Email {get; init;} = string.Empty;

    [JsonConverter(typeof(DayMonthYearDateOnlyConverter))]
    public DateOnly? FirstContactedAt {get; init;} = null;
}


public sealed record UpdateCustomerRequest
{
    [Required, MaxLength(200)]
    public string Name {get; init;} = string.Empty;

    [Required, EmailAddress]
    public string Email {get; init;} = string.Empty;

    public bool IsActive {get; init;}
    [Required]
    public byte[] RowVersion {get; init;} = [];

    
}

public sealed record CustomerResponse
{
    public required int Id {get; init;}
    public required string Name {get; init;} = string.Empty;
    public required string Email {get; init;} = string.Empty;
    public required bool IsActive {get; init;}
    public required DateTime CreatedAt {get; init;} = DateTime.UtcNow;
    public DateTime? UpdatedAt {get; init;} = null;
    public byte[] RowVersion {get; init;} = [];
}

public static class CustomerMappings
{
    public static CustomerResponse ToResponse(this Customer c) => new ()
    {
        Id = c.Id,
        Name = c.Name,
        Email = c.Email,
        IsActive = c.IsActive,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        RowVersion = c.RowVersion
    };

    public static Customer ToDomain(this CreateCustomerRequest request) => new ()
    {
        Name = request.Name,
        Email = request.Email,
    };

    public static Customer ToDomain(this UpdateCustomerRequest request) => new ()
    {
        Name = request.Name,
        Email = request.Email,
        IsActive = request.IsActive,
        UpdatedAt = DateTime.UtcNow,
    };
}

public sealed record ContactResponse(int Id, int CustomerId, ContactType Type, string Value);

public static class ContactMappings
{
    public static ContactResponse ToResponse(this Contact c) => new (c.Id, c.CustomerId, c.Type, c.Value);
}

internal class CustomerPerMonthResponse
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int Count { get; set; }
}
