namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;

public interface ICampaignsMetrics
{
    void CampanhaCriada();
    void CampanhaAtualizada(string status);
    void DoacaoRecebida(decimal valor);
    void DoacaoRecusada(string motivo);
}
