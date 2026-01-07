namespace UrlValidationService.Shared.Configuration;

/// <summary>
/// MongoDB database settings
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string CollectionName { get; set; } = "UrlValidationCollection";
    public int BatchSize { get; set; } = 10;
    public int ValidationBatchSize { get; set; } = 100;
}
