using Application.Common;
using Application.Interfaces;
using Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // BindConfiguration resolves IConfiguration from the container, so AddApplication
        // keeps its parameterless signature while still reading config sections.
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName);
        services.AddOptions<GatewayOptions>().BindConfiguration(GatewayOptions.SectionName);

        services.AddScoped<ITodoService, TodoService>();
        services.AddScoped<ITokenService, TokenService>();

        return services;
    }
}
