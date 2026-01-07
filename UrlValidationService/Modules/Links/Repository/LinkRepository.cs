using Microsoft.Extensions.Options;
using MongoDB.Driver;
using UrlValidationService.Modules.Links.Entities;
using UrlValidationService.Shared.Configuration;

namespace UrlValidationService.Modules.Links.Repository;

/// <summary>
/// MongoDB repository for Link CRUD operations
/// </summary>
public class LinkRepository : ILinkRepository
{
    private readonly IMongoCollection<Link> _linksCollection;
    private readonly MongoDbSettings _settings;

    public LinkRepository(IOptions<MongoDbSettings> settings)
    {
        _settings = settings.Value;
        
        var mongoClient = new MongoClient(_settings.ConnectionString);
        var mongoDatabase = mongoClient.GetDatabase(_settings.DatabaseName);
        _linksCollection = mongoDatabase.GetCollection<Link>(_settings.CollectionName);
    }

    public async Task<List<Link>> GetAllAsync()
    {
        return await _linksCollection.Find(_ => true).ToListAsync();
    }

    public async Task<List<Link>> GetBrokenLinksAsync()
    {
        var filter = Builders<Link>.Filter.Eq(x => x.IsValid, false);
        return await _linksCollection.Find(filter).ToListAsync();
    }

    public async Task<List<Link>> GetUnvalidatedLinksAsync(int batchSize)
    {
        //var findOptions = new FindOptions<Link>
        //{
        //    Limit = batchSize,
        //    Skip = 90
        //};
        var filter = Builders<Link>.Filter.Eq(x => x.IsValid, null);
        return await _linksCollection
            .Find(filter)
            .Limit(batchSize)
            .ToListAsync();
    }

    public async Task<long> GetUnvalidatedLinksCountAsync()
    {
        var filter = Builders<Link>.Filter.Eq(x => x.IsValid, null);
        return await _linksCollection.CountDocumentsAsync(filter);
    }

    public async Task<List<Link>> GetNextBatchAsync(int batchSize)
    {
        // Same as GetUnvalidatedLinksAsync - fetches next batch of unvalidated links
        return await GetUnvalidatedLinksAsync(batchSize);
    }

    public async Task<Link?> GetByIdAsync(string id)
    {
        return await _linksCollection.Find(x => x.Id == id).FirstOrDefaultAsync();
    }

    public async Task<List<Link>> GetByIdsAsync(List<string> ids)
    {
        var filter = Builders<Link>.Filter.In(x => x.Id, ids);
        return await _linksCollection.Find(filter).ToListAsync();
    }

    public async Task<Link> CreateAsync(Link link)
    {
        await _linksCollection.InsertOneAsync(link);
        return link;
    }

    public async Task<List<Link>> CreateManyAsync(List<Link> links)
    {
        if (links == null || links.Count == 0)
        {
            return new List<Link>();
        }

        await _linksCollection.InsertManyAsync(links);
        return links;
    }

    public async Task<bool> UpdateAsync(string id, Link link)
    {
        var result = await _linksCollection.ReplaceOneAsync(x => x.Id == id, link);
        return result.ModifiedCount > 0;
    }

    public async Task<bool> UpdateValidationDetailsAsync(string id, bool isValid, DateTime validatedAt, int statusCode, string statusMessage, string? failureReason, double responseTimeMs)
    {
        var filter = Builders<Link>.Filter.Eq(x => x.Id, id);
        var update = Builders<Link>.Update
            .Set(x => x.IsValid, isValid)
            .Set(x => x.ValidatedAt, validatedAt)
            .Set(x => x.StatusCode, statusCode)
            .Set(x => x.StatusMessage, statusMessage)
            .Set(x => x.FailureReason, failureReason)
            .Set(x => x.ResponseTimeMs, responseTimeMs);

        var result = await _linksCollection.UpdateOneAsync(filter, update);
        return result.ModifiedCount > 0;
    }

    public async Task<int> UpdateManyValidationDetailsAsync(List<(string Id, bool IsValid, DateTime ValidatedAt, int StatusCode, string StatusMessage, string? FailureReason, double ResponseTimeMs)> updates)
    {
        if (updates == null || updates.Count == 0)
        {
            return 0;
        }

        var bulkOps = new List<WriteModel<Link>>();

        foreach (var update in updates)
        {
            var filter = Builders<Link>.Filter.Eq(x => x.Id, update.Id);
            var updateDef = Builders<Link>.Update
                .Set(x => x.IsValid, update.IsValid)
                .Set(x => x.ValidatedAt, update.ValidatedAt)
                .Set(x => x.StatusCode, update.StatusCode)
                .Set(x => x.StatusMessage, update.StatusMessage)
                .Set(x => x.FailureReason, update.FailureReason)
                .Set(x => x.ResponseTimeMs, update.ResponseTimeMs);

            bulkOps.Add(new UpdateOneModel<Link>(filter, updateDef));
        }

        var result = await _linksCollection.BulkWriteAsync(bulkOps);
        return (int)result.ModifiedCount;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _linksCollection.DeleteOneAsync(x => x.Id == id);
        return result.DeletedCount > 0;
    }

    public async Task<long> CountAsync()
    {
        return await _linksCollection.CountDocumentsAsync(_ => true);
    }
}
