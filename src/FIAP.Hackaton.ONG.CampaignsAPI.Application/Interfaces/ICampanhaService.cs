using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;

public interface ICampanhaService
{
    Task<CampanhaResponse> CriarAsync(CriarCampanhaRequest request, string gestorId, string? correlationId, CancellationToken cancellationToken);
    Task<CampanhaResponse> AtualizarAsync(Guid id, AtualizarCampanhaRequest request, string? correlationId, CancellationToken cancellationToken);
    Task<CampanhaResponse> AlterarStatusAsync(Guid id, StatusCampanha status, string? correlationId, CancellationToken cancellationToken);
    Task<CampanhaResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<CampanhaResponse>> ListarAsync(StatusCampanha? status, CancellationToken cancellationToken);
    Task<IReadOnlyList<CampanhaTransparenciaResponse>> ListarTransparenciaAsync(CancellationToken cancellationToken);
    Task<CampanhaTransparenciaResponse> ObterTransparenciaAsync(Guid id, CancellationToken cancellationToken);
}
