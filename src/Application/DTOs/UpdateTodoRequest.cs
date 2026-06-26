namespace Application.DTOs;

// Request body for PUT /todos/{id}.
public record UpdateTodoRequest
{
    public string Title { get; init; } = string.Empty;
    public bool IsDone { get; init; }
}
