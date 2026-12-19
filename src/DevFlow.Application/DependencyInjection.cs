using DevFlow.Application.Interfaces;
using DevFlow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DevFlow.Application;

/// <summary>
/// Extension methods for registering Application layer services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IProjectService, ProjectService>();
        return services;
    }
}
