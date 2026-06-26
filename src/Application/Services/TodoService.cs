using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class TodoService : ITodoService
{
    private readonly ITodoRepository _todoRepository;

    public TodoService(ITodoRepository todoRepository)
    {
        _todoRepository = todoRepository;
    }

    public async Task<Result<IReadOnlyList<Todo>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var todos = await _todoRepository.GetAllAsync(cancellationToken);
        return Result.Success(todos);
    }

    public async Task<Result<Todo>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var todo = await _todoRepository.GetByIdAsync(id, cancellationToken);
        if (todo is null)
        {
            return Result.Failure<Todo>(Error.NotFound("Todo.NotFound", $"Todo '{id}' was not found."));
        }

        return Result.Success(todo);
    }

    public async Task<Result<Todo>> CreateAsync(CreateTodoRequest request, CancellationToken cancellationToken = default)
    {
        // Inline validation only - no FluentValidation in the playground.
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result.Failure<Todo>(Error.Validation("Todo.Title", "Title is required."));
        }

        var todo = new Todo
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            IsDone = request.IsDone,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _todoRepository.AddAsync(todo, cancellationToken);
        return Result.Success(created);
    }

    public async Task<Result<Todo>> UpdateAsync(Guid id, UpdateTodoRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result.Failure<Todo>(Error.Validation("Todo.Title", "Title is required."));
        }

        var existing = await _todoRepository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return Result.Failure<Todo>(Error.NotFound("Todo.NotFound", $"Todo '{id}' was not found."));
        }

        var updated = existing with
        {
            Title = request.Title.Trim(),
            IsDone = request.IsDone
        };

        var result = await _todoRepository.UpdateAsync(updated, cancellationToken);
        if (result is null)
        {
            return Result.Failure<Todo>(Error.NotFound("Todo.NotFound", $"Todo '{id}' was not found."));
        }

        return Result.Success(result);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var deleted = await _todoRepository.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return Result.Failure(Error.NotFound("Todo.NotFound", $"Todo '{id}' was not found."));
        }

        return Result.Success();
    }
}
