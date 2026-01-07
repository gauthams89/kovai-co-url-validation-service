using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UrlValidationService.Modules.Links.Entities;

/// <summary>
/// Link entity stored in MongoDB
/// </summary>
public class Link
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("url")]
    [BsonRequired]
    public string Url { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("isValid")]
    public bool? IsValid { get; set; }

    [BsonElement("validatedAt")]
    public DateTime? ValidatedAt { get; set; }

    [BsonElement("statusCode")]
    public int? StatusCode { get; set; }

    [BsonElement("statusMessage")]
    public string? StatusMessage { get; set; }

    [BsonElement("failureReason")]
    public string? FailureReason { get; set; }

    [BsonElement("responseTimeMs")]
    public double? ResponseTimeMs { get; set; }
}
