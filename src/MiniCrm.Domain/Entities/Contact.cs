namespace MiniCrm.Domain.Entities;

public sealed class Contact
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public ContactType Type { get; init; } = ContactType.Unknown;
    public string Value { get; init; } = string.Empty;
}