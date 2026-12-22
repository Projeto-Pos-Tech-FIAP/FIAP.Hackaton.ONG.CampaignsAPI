using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence;

public sealed class MongoIndexesInitializer : BackgroundService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<MongoIndexesInitializer> _logger;

    public MongoIndexesInitializer(MongoDbContext context, ILogger<MongoIndexesInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _context.Campanhas.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<CampanhaDocument>(
                        Builders<CampanhaDocument>.IndexKeys.Ascending(d => d.Status).Ascending(d => d.DataFim),
                        new CreateIndexOptions { Name = "ix_status_dataFim" }),
                    new CreateIndexModel<CampanhaDocument>(
                        Builders<CampanhaDocument>.IndexKeys.Descending(d => d.CriadaEm),
                        new CreateIndexOptions { Name = "ix_criadaEm" })
                ], stoppingToken);

                _logger.LogInformation("Índices do MongoDB garantidos na coleção {Colecao}", MongoDbContext.CampanhasCollection);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                tentativa++;
                var espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(tentativa, 5))));
                _logger.LogWarning(ex, "Falha ao criar índices do MongoDB (tentativa {Tentativa}). Nova tentativa em {Espera}", tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
        }
    }
}
