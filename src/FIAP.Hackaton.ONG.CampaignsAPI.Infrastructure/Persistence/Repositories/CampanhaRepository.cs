using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Repositories;

public sealed class CampanhaRepository : ICampanhaRepository
{
    private readonly IMongoCollection<CampanhaDocument> _collection;

    public CampanhaRepository(MongoDbContext context)
    {
        _collection = context.Campanhas;
    }

    public Task AdicionarAsync(Campanha campanha, CancellationToken cancellationToken) =>
        _collection.InsertOneAsync(CampanhaDocument.FromDomain(campanha), cancellationToken: cancellationToken);

    public Task AtualizarAsync(Campanha campanha, CancellationToken cancellationToken)
    {
        var update = Builders<CampanhaDocument>.Update
            .Set(d => d.Titulo, campanha.Titulo)
            .Set(d => d.Descricao, campanha.Descricao)
            .Set(d => d.DataInicio, campanha.DataInicio)
            .Set(d => d.DataFim, campanha.DataFim)
            .Set(d => d.MetaFinanceira, campanha.MetaFinanceira)
            .Set(d => d.Status, campanha.Status)
            .Set(d => d.AtualizadaEm, campanha.AtualizadaEm);

        return _collection.UpdateOneAsync(d => d.Id == campanha.Id, update, cancellationToken: cancellationToken);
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
