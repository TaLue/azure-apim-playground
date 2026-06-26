using System.Collections.Concurrent;
using Domain.Entities;
using Domain.Interfaces;

namespace Infrastructure.Repositories;

// In-memory store for the playground. Registered as a singleton so data survives across requests.
public class InMemoryTodoRepository : ITodoRepository
{
    private readonly ConcurrentDictionary<Guid, Todo> _todos = new();

    public Task<IReadOnlyList<Todo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Todo> todos = _todos.Values
            .OrderBy(t => t.CreatedAt)
            .ToList();

        return Task.FromResult(todos);
    }

    public Task<Todo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _todos.TryGetValue(id, out var todo);
        return Task.FromResult(todo);
    }

    public Task<Todo> AddAsync(Todo todo, CancellationToken cancellationToken = default)
    {
        _todos[todo.Id] = todo;
        return Task.FromResult(todo);
    }

    public Task<Todo?> UpdateAsync(Todo todo, CancellationToken cancellationToken = default)
    {
        if (!_todos.ContainsKey(todo.Id))
        {
            return Task.FromResult<Todo?>(null);
        }

        _todos[todo.Id] = todo;
        return Task.FromResult<Todo?>(todo);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var removed = _todos.TryRemove(id, out _);
        return Task.FromResult(removed);
    }
}
