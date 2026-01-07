namespace UrlValidationService.Modules.Links;

/// <summary>
/// Request model for adding links
/// </summary>
public record AddLinksRequest(List<string> Links);

/// <summary>
/// Response model for a single link
/// </summary>
public record LinkResponse(
    string Id,
    string Url,
    DateTime CreatedAt,
    bool? IsValid,
    DateTime? ValidatedAt
);

/// <summary>
/// Response model for adding multiple links
/// </summary>
public record AddLinksResponse(
    int TotalLinksReceived,
    int TotalLinksAdded,
    List<LinkResponse> Links
);

/// <summary>
/// Response model for a validated link
/// </summary>
public record ValidatedLinkResponse(
    string Id,
    string Url,
    bool IsValid,
    int StatusCode,
    string StatusMessage,
    double ResponseTimeMs,
    string? ErrorMessage,
    DateTime ValidatedAt
);

/// <summary>
/// Response model for link validation trigger
/// </summary>
public record ValidateLinksResponse(
    int TotalLinks,
    int ValidLinks,
    int BrokenLinks,
    int UpdatedLinks,
    double TotalDurationMs,
    List<ValidatedLinkResponse> Results
);

/// <summary>
/// Response model for a broken link with failure details
/// </summary>
public record BrokenLinkResponse(
    string Id,
    string Url,
    string FailureReason,
    int? StatusCode,
    string? StatusMessage,
    double? ResponseTimeMs,
    DateTime CreatedAt,
    DateTime? LastValidatedAt
);

/// <summary>
/// Response model for broken links endpoint
/// </summary>
public record BrokenLinksResponse(
    int TotalBrokenLinks,
    List<BrokenLinkResponse> BrokenLinks
);
