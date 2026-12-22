using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    public const string CampanhasCollection = "campanhas";

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        Database = client.GetDatabase(options.Value.Database);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<CampanhaDocument> Campanhas => Database.GetCollection<CampanhaDocument>(CampanhasCollection);
}
