using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Interfaces;

// Application use-cases for Todo. Returns Result so the controller stays free of exceptions.
public interface ITodoService
{
    Task<Result<IReadOnlyList<Todo>>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Result<Todo>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<Todo>> CreateAsync(CreateTodoRequest request, CancellationToken cancellationToken = default);

    Task<Result<Todo>> UpdateAsync(Guid id, UpdateTodoRequest request, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
