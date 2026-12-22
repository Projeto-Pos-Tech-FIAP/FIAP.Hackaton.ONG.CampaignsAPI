using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;

public interface IDoacaoService
{
    Task<DoacaoRecebidaResponse> RegistrarIntencaoAsync(
        CriarDoacaoRequest request,
        UsuarioAutenticado doador,
        string? correlationId,
        CancellationToken cancellationToken);
}
