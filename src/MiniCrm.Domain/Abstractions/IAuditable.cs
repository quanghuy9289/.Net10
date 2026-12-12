namespace MiniCrm.Domain.Abstractions;

public interface IAuditable
{
    /// <summary>
    ///  only getter, because the value is set by the system when the entity is created
    /// </summary>
    DateTimeOffset CreatedAt { get; }
    DateTimeOffset? UpdatedAt { get; }
}