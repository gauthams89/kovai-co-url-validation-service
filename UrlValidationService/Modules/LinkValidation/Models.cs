namespace UrlValidationService.Modules.LinkValidation;

/// <summary>
/// Response model for link validation trigger
/// </summary>
public record ValidateLinksResponse(
    int TotalLinks,
    int ValidLinks,
    int BrokenLinks,
    int UpdatedLinks,
    double TotalDurationMs,
    List<ValidatedLinkResult> Results
);

/// <summary>
/// Individual link validation result
/// </summary>
public record ValidatedLinkResult(
    string Id,
    string Url,
    bool IsValid,
    int StatusCode,
    string StatusMessage,
    double ResponseTimeMs,
    string? ErrorMessage,
    DateTime ValidatedAt
);
