using UrlValidationService.Modules.Links.Entities;

namespace UrlValidationService.Modules.Links.Repository;

/// <summary>
/// Repository interface for Link CRUD operations
/// </summary>
public interface ILinkRepository
{
    Task<List<Link>> GetAllAsync();
    Task<List<Link>> GetBrokenLinksAsync();
    Task<List<Link>> GetUnvalidatedLinksAsync(int batchSize);
    Task<long> GetUnvalidatedLinksCountAsync();
    Task<List<Link>> GetNextBatchAsync(int batchSize);
    Task<Link?> GetByIdAsync(string id);
    Task<List<Link>> GetByIdsAsync(List<string> ids);
    Task<Link> CreateAsync(Link link);
    Task<List<Link>> CreateManyAsync(List<Link> links);
    Task<bool> UpdateAsync(string id, Link link);
    Task<bool> UpdateValidationDetailsAsync(string id, bool isValid, DateTime validatedAt, int statusCode, string statusMessage, string? failureReason, double responseTimeMs);
    Task<int> UpdateManyValidationDetailsAsync(List<(string Id, bool IsValid, DateTime ValidatedAt, int StatusCode, string StatusMessage, string? FailureReason, double ResponseTimeMs)> updates);
    Task<bool> DeleteAsync(string id);
    Task<long> CountAsync();
}
