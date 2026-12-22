using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;

public interface ICampanhaRepository
{
    Task AdicionarAsync(Campanha campanha, IntegrationEvent evento, string routingKey, CancellationToken cancellationToken);
    Task AtualizarAsync(Campanha campanha, IntegrationEvent evento, string routingKey, CancellationToken cancellationToken);
    Task<Campanha?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Campanha>> ListarAsync(StatusCampanha? status, CancellationToken cancellationToken);
}
