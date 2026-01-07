using UrlValidationService.Modules.Links;

namespace UrlValidationService.Shared.Extensions;

/// <summary>
/// Extension methods for registering all module services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds all module services to the dependency injection container
    /// </summary>
    public static IServiceCollection AddModules(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Links Module (includes validation service and repository)
        services.AddLinksModule(configuration);

        return services;
    }
}
