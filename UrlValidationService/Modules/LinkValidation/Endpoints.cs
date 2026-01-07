using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UrlValidationService.Modules.Links.Repository;
using UrlValidationService.Modules.Links.Services;
using UrlValidationService.Shared.Configuration;
using UrlValidationService.Shared.Contracts;
using UrlValidationService.Shared.Models;

namespace UrlValidationService.Modules.LinkValidation;

/// <summary>
/// Link Validation endpoints module
/// </summary>
public class LinkValidationEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/links")
            .WithTags("Link Validation")
            .WithOpenApi();

        group.MapPost("/validate", ValidateLinks)
            .WithName("ValidateLinks")
            .WithDescription("Validate all stored links and update their status");
    }

    private static async Task<IResult> ValidateLinks(
        [FromServices] ILinkRepository repository,
        [FromServices] ILinkValidationService validationService,
        [FromServices] IOptions<MongoDbSettings> settings,
        [FromServices] ILogger<LinkValidationEndpoints> logger)
    {
        var stopwatch = Stopwatch.StartNew();
        var validationBatchSize = settings.Value.ValidationBatchSize;
        
        try
        {
            logger.LogInformation("Checking for unvalidated links...");
            var totalUnvalidatedCount = await repository.GetUnvalidatedLinksCountAsync();

            if (totalUnvalidatedCount == 0)
            {
                return Results.Ok(
                    ApiResponse<ValidateLinksResponse>.SuccessResponse(
                        new ValidateLinksResponse(0, 0, 0, 0, 0, new List<ValidatedLinkResult>()),
                        "No unvalidated links found"
                    )
                );
            }

            logger.LogInformation("Found {Count} unvalidated links. Processing in batches of {BatchSize}...", 
                totalUnvalidatedCount, validationBatchSize);

            var allValidationResults = new List<ValidatedLinkResult>();
            var totalProcessed = 0;
            var totalValid = 0;
            var totalBroken = 0;
            var totalUpdated = 0;

            // Process unvalidated links in batches
            while (true)
            {
                // Fetch next batch of unvalidated links
                var linksBatch = await repository.GetNextBatchAsync(validationBatchSize);
                
                if (linksBatch.Count == 0)
                {
                    logger.LogInformation("No more unvalidated links to process");
                    break;
                }

                logger.LogInformation("Processing batch of {Count} links", linksBatch.Count);

                var urls = linksBatch.Select(l => l.Url).ToList();
                var validationResults = await validationService.ValidateLinksAsync(urls);

                var updates = new List<(string Id, bool IsValid, DateTime ValidatedAt, int StatusCode, string StatusMessage, string? FailureReason, double ResponseTimeMs)>();
                var validatedAt = DateTime.UtcNow;

                var linkDict = linksBatch.ToDictionary(l => l.Url, l => l.Id!);

                foreach (var result in validationResults)
                {
                    if (linkDict.TryGetValue(result.Url, out var linkId))
                    {
                        var failureReason = result.IsValid ? null : (result.ErrorMessage ?? result.StatusMessage);
                        updates.Add((
                            linkId,
                            result.IsValid,
                            validatedAt,
                            result.StatusCode,
                            result.StatusMessage,
                            failureReason,
                            result.ResponseTimeMs
                        ));

                        allValidationResults.Add(new ValidatedLinkResult(
                            linkId,
                            result.Url,
                            result.IsValid,
                            result.StatusCode,
                            result.StatusMessage,
                            result.ResponseTimeMs,
                            result.ErrorMessage,
                            validatedAt
                        ));
                    }
                }

                logger.LogInformation("Updating validation status for {Count} links in batch", updates.Count);
                var updatedCount = await repository.UpdateManyValidationDetailsAsync(updates);

                var batchValidCount = validationResults.Count(r => r.IsValid);
                var batchBrokenCount = validationResults.Count - batchValidCount;

                totalProcessed += linksBatch.Count;
                totalValid += batchValidCount;
                totalBroken += batchBrokenCount;
                totalUpdated += updatedCount;

                logger.LogInformation(
                    "Batch complete: {Processed} links processed, {Valid} valid, {Broken} broken",
                    linksBatch.Count, batchValidCount, batchBrokenCount);
            }

            stopwatch.Stop();

            var response = new ValidateLinksResponse(
                totalProcessed,
                totalValid,
                totalBroken,
                totalUpdated,
                stopwatch.Elapsed.TotalMilliseconds,
                allValidationResults
            );

            logger.LogInformation(
                "Validation completed: {Total} links, {Valid} valid, {Broken} broken, Duration: {Duration}ms",
                totalProcessed, totalValid, totalBroken, stopwatch.Elapsed.TotalMilliseconds);

            return Results.Ok(
                ApiResponse<ValidateLinksResponse>.SuccessResponse(
                    response,
                    $"Successfully validated {totalProcessed} links: {totalValid} valid, {totalBroken} broken"
                )
            );
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(ex, "Error occurred during link validation");
            
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500,
                title: "An error occurred during link validation"
            );
        }
    }
}
