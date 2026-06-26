using Domain.Entities;

namespace Domain.Interfaces;

// Persistence abstraction owned by the Domain layer (Clean Architecture inversion).
// The concrete store lives in Infrastructure.
public interface ITodoRepository
{
    Task<IReadOnlyList<Todo>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Todo?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Todo> AddAsync(Todo todo, CancellationToken cancellationToken = default);

    Task<Todo?> UpdateAsync(Todo todo, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
