using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UrlValidationService.Modules.Links.Entities;
using UrlValidationService.Modules.Links.Repository;
using UrlValidationService.Shared.Configuration;
using UrlValidationService.Shared.Contracts;
using UrlValidationService.Shared.Models;

namespace UrlValidationService.Modules.Links;

/// <summary>
/// Links endpoints module
/// </summary>
public class LinksEndpoints : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/links")
            .WithTags("Links")
            .WithOpenApi();

        group.MapPost("/", AddLinks)
            .WithName("AddLinks")
            .WithDescription("Add multiple URLs to the database");

        group.MapGet("/broken", GetBrokenLinks)
            .WithName("GetBrokenLinks")
            .WithDescription("Get all links marked as broken with failure details");
    }

    private static async Task<IResult> AddLinks(
        [FromBody] AddLinksRequest request,
        [FromServices] ILinkRepository repository,
        [FromServices] IOptions<MongoDbSettings> settings)
    {
        if (request.Links == null || request.Links.Count == 0)
        {
            return Results.BadRequest(
                ApiResponse<AddLinksResponse>.FailureResponse(
                    "No links provided",
                    new List<string> { "Links array cannot be empty" }
                )
            );
        }

        var batchSize = settings.Value.BatchSize;
        var allLinks = new List<Link>();

        // Process URLs in batches
        for (int i = 0; i < request.Links.Count; i += batchSize)
        {
            var batch = request.Links.Skip(i).Take(batchSize).ToList();
            
            var linksToAdd = batch.Select(url => new Link
            {
                Url = url,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            var savedLinks = await repository.CreateManyAsync(linksToAdd);
            allLinks.AddRange(savedLinks);
        }

        var response = new AddLinksResponse(
            request.Links.Count,
            allLinks.Count,
            allLinks.Select(l => new LinkResponse(
                l.Id!,
                l.Url,
                l.CreatedAt,
                l.IsValid,
                l.ValidatedAt
            )).ToList()
        );

        return Results.Ok(
            ApiResponse<AddLinksResponse>.SuccessResponse(
                response,
                $"Successfully added {allLinks.Count} links in batches of {batchSize}"
            )
        );
    }

    private static async Task<IResult> GetBrokenLinks(
        [FromServices] ILinkRepository repository,
        [FromServices] ILogger<LinksEndpoints> logger)
    {
        try
        {
            logger.LogInformation("Fetching broken links from database");
            
            var brokenLinks = await repository.GetBrokenLinksAsync();

            var response = new BrokenLinksResponse(
                brokenLinks.Count,
                brokenLinks.Select(link => new BrokenLinkResponse(
                    link.Id!,
                    link.Url,
                    link.FailureReason ?? "Unknown failure",
                    link.StatusCode,
                    link.StatusMessage,
                    link.ResponseTimeMs,
                    link.CreatedAt,
                    link.ValidatedAt
                )).ToList()
            );

            logger.LogInformation("Retrieved {Count} broken links", brokenLinks.Count);

            return Results.Ok(
                ApiResponse<BrokenLinksResponse>.SuccessResponse(
                    response,
                    $"Found {brokenLinks.Count} broken links"
                )
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while fetching broken links");
            
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500,
                title: "An error occurred while fetching broken links"
            );
        }
    }
}
