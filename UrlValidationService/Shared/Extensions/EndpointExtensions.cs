using System.Reflection;
using UrlValidationService.Shared.Contracts;

namespace UrlValidationService.Shared.Extensions;

/// <summary>
/// Extension methods for registering endpoint modules
/// </summary>
public static class EndpointExtensions
{
    /// <summary>
    /// Maps all endpoint modules from the specified assembly
    /// </summary>
    public static IEndpointRouteBuilder MapEndpointModules(this IEndpointRouteBuilder app)
    {
        var endpointModules = DiscoverEndpointModules();

        foreach (var module in endpointModules)
        {
            module.MapEndpoints(app);
        }

        return app;
    }

    /// <summary>
    /// Discovers all endpoint modules in the assembly
    /// </summary>
    private static IEnumerable<IEndpointModule> DiscoverEndpointModules()
    {
        var assembly = Assembly.GetExecutingAssembly();

        var moduleTypes = assembly.GetTypes()
            .Where(t => typeof(IEndpointModule).IsAssignableFrom(t) && t is { IsInterface: false, IsAbstract: false });

        foreach (var moduleType in moduleTypes)
        {
            if (Activator.CreateInstance(moduleType) is IEndpointModule module)
            {
                yield return module;
            }
        }
    }
}
