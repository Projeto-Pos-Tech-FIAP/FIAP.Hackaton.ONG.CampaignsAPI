using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Repositories;

public sealed class CampanhaRepository : ICampanhaRepository
{
    private readonly IMongoCollection<CampanhaDocument> _collection;
    private readonly OutboxSinal _sinal;

    public CampanhaRepository(MongoDbContext context, OutboxSinal sinal)
    {
        _collection = context.Campanhas;
        _sinal = sinal;
    }

    public async Task AdicionarAsync(Campanha campanha, IntegrationEvent evento, string routingKey, CancellationToken cancellationToken)
    {
        var documento = CampanhaDocument.FromDomain(campanha);
        documento.Outbox = [OutboxEntry.Criar(evento, routingKey)];

        await _collection.InsertOneAsync(documento, cancellationToken: cancellationToken);
        _sinal.Notificar();
    }

    public async Task AtualizarAsync(Campanha campanha, IntegrationEvent evento, string routingKey, CancellationToken cancellationToken)
    {
        var update = Builders<CampanhaDocument>.Update
            .Set(d => d.Titulo, campanha.Titulo)
            .Set(d => d.Descricao, campanha.Descricao)
            .Set(d => d.DataInicio, campanha.DataInicio)
            .Set(d => d.DataFim, campanha.DataFim)
            .Set(d => d.MetaFinanceira, campanha.MetaFinanceira)
            .Set(d => d.Status, campanha.Status)
            .Set(d => d.AtualizadaEm, campanha.AtualizadaEm)
            .Push(d => d.Outbox, OutboxEntry.Criar(evento, routingKey));

        await _collection.UpdateOneAsync(d => d.Id == campanha.Id, update, cancellationToken: cancellationToken);
        _sinal.Notificar();
    }

    public async Task<Campanha?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var documento = await _collection.Find(d => d.Id == id).FirstOrDefaultAsync(cancellationToken);
        return documento?.ToDomain();
    }

    public async Task<IReadOnlyList<Campanha>> ListarAsync(StatusCampanha? status, CancellationToken cancellationToken)
    {
        var filtro = status is null
            ? Builders<CampanhaDocument>.Filter.Empty
            : Builders<CampanhaDocument>.Filter.Eq(d => d.Status, status.Value);

        var documentos = await _collection
            .Find(filtro)
            .SortByDescending(d => d.CriadaEm)
            .ToListAsync(cancellationToken);

        return documentos.Select(d => d.ToDomain()).ToList();
    }
}
