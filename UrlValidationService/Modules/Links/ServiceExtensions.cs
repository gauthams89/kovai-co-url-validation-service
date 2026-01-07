using UrlValidationService.Modules.Links.Repository;
using UrlValidationService.Modules.Links.Services;
using UrlValidationService.Shared.Configuration;

namespace UrlValidationService.Modules.Links;

/// <summary>
/// Extension methods for registering Links module services
/// </summary>
public static class ServiceExtensions
{
    public static IServiceCollection AddLinksModule(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure MongoDB settings
        services.Configure<MongoDbSettings>(
            configuration.GetSection(nameof(MongoDbSettings)));

        // Register HttpClient for link validation
        services.AddHttpClient("LinkValidator", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "UrlValidationService/1.0");
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5
        });

        // Register repository
        services.AddScoped<ILinkRepository, LinkRepository>();

        // Register validation service
        services.AddScoped<ILinkValidationService, LinkValidationService>();

        return services;
    }
}
