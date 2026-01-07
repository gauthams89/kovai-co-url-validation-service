namespace UrlValidationService.Shared.Contracts;

/// <summary>
/// Contract for registering endpoint modules using vertical slice architecture
/// </summary>
public interface IEndpointModule
{
    /// <summary>
    /// Maps endpoints for this module
    /// </summary>
    /// <param name="app">The endpoint route builder</param>
    void MapEndpoints(IEndpointRouteBuilder app);
}
