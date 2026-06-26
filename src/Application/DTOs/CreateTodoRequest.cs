namespace Application.DTOs;

// Request body for POST /todos.
public record CreateTodoRequest
{
    public string Title { get; init; } = string.Empty;
    public bool IsDone { get; init; }
}
