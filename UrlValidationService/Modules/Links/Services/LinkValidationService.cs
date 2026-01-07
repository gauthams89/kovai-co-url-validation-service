using System.Net;
using Microsoft.Extensions.Options;
using UrlValidationService.Shared.Configuration;

namespace UrlValidationService.Modules.Links.Services;

/// <summary>
/// Service for validating links by making HTTP requests
/// </summary>
public interface ILinkValidationService
{
    Task<LinkValidationResult> ValidateLinkAsync(string url);
    Task<List<LinkValidationResult>> ValidateLinksAsync(List<string> urls);
}

public class LinkValidationService : ILinkValidationService
{
    private readonly HttpClient _httpClient;
    private readonly int _batchSize;
    private readonly int _maxDegreeOfParallelism;

    public LinkValidationService(
        IHttpClientFactory httpClientFactory,
        IOptions<MongoDbSettings> settings)
    {
        _httpClient = httpClientFactory.CreateClient("LinkValidator");
        _batchSize = settings.Value.BatchSize;
        _maxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount * 2);
    }

    public async Task<LinkValidationResult> ValidateLinkAsync(string url)
    {
        var startTime = DateTime.UtcNow;
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Head, url);
            var response = await _httpClient.SendAsync(request);
            
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            return new LinkValidationResult(
                url,
                response.IsSuccessStatusCode,
                (int)response.StatusCode,
                response.ReasonPhrase ?? string.Empty,
                duration,
                null
            );
        }
        catch (HttpRequestException ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            return new LinkValidationResult(
                url,
                false,
                0,
                "Request Failed",
                duration,
                ex.Message
            );
        }
        catch (TaskCanceledException)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            return new LinkValidationResult(
                url,
                false,
                0,
                "Timeout",
                duration,
                "Request timed out"
            );
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            return new LinkValidationResult(
                url,
                false,
                0,
                "Error",
                duration,
                ex.Message
            );
        }
    }

    public async Task<List<LinkValidationResult>> ValidateLinksAsync(List<string> urls)
    {
        var results = new List<LinkValidationResult>();
        
        // Process URLs in batches for scalability
        for (int i = 0; i < urls.Count; i += _batchSize)
        {
            var batch = urls.Skip(i).Take(_batchSize).ToList();
            
            // Use parallel processing within each batch
            var batchResults = await ProcessBatchAsync(batch);
            results.AddRange(batchResults);
        }

        return results;
    }

    private async Task<List<LinkValidationResult>> ProcessBatchAsync(List<string> urls)
    {
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxDegreeOfParallelism
        };

        var results = new List<LinkValidationResult>();
        var semaphore = new SemaphoreSlim(1, 1);

        await Parallel.ForEachAsync(urls, options, async (url, cancellationToken) =>
        {
            var result = await ValidateLinkAsync(url);
            
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                results.Add(result);
            }
            finally
            {
                semaphore.Release();
            }
        });

        return results;
    }
}

public record LinkValidationResult(
    string Url,
    bool IsValid,
    int StatusCode,
    string StatusMessage,
    double ResponseTimeMs,
    string? ErrorMessage
);
