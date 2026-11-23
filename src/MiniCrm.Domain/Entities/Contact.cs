namespace MiniCrm.Domain.Entities;

public sealed class Contact
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid CustomerId { get; init; }
    public ContactType Type { get; init; } = ContactType.Unknown;
    public string Value { get; init; } = string.Empty;
}