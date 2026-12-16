namespace MiniCrm.Domain.Entities;

public sealed class Note
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
