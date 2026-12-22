using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;

public interface ICampanhaRepository
{
    Task AdicionarAsync(Campanha campanha, CancellationToken cancellationToken);
    Task AtualizarAsync(Campanha campanha, CancellationToken cancellationToken);
    Task<Campanha?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Campanha>> ListarAsync(StatusCampanha? status, CancellationToken cancellationToken);
}
