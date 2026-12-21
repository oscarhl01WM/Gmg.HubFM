using Microsoft.Extensions.DependencyInjection;

namespace Hub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Register approved persistence and integration adapters here as features add them.
        return services;
    }
}

