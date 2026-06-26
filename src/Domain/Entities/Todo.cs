namespace Domain.Entities;

// Core domain entity. Kept as an immutable record; updates produce a new instance.
public record Todo
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsDone { get; init; }
    public DateTime CreatedAt { get; init; }
}
