using Domain.Interfaces;
using Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Singleton: the in-memory dictionary must persist across requests.
        services.AddSingleton<ITodoRepository, InMemoryTodoRepository>();

        return services;
    }
}
