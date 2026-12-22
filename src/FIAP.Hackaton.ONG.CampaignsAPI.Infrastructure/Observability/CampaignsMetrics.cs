using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using Prometheus;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Observability;

public sealed class CampaignsMetrics : ICampaignsMetrics
{
    private static readonly Counter CampanhasCriadas = Metrics.CreateCounter(
        "conexao_campanhas_criadas_total",
        "Campanhas criadas por gestores da ONG.");

    private static readonly Counter CampanhasAtualizadas = Metrics.CreateCounter(
        "conexao_campanhas_atualizadas_total",
        "Campanhas editadas ou com status alterado, pelo status resultante.",
        "status");

    private static readonly Counter DoacoesRecebidas = Metrics.CreateCounter(
        "conexao_doacoes_recebidas_total",
        "Intenções de doação aceitas pela API e publicadas no broker.");

    private static readonly Counter ValorDoacoesRecebidas = Metrics.CreateCounter(
        "conexao_doacoes_recebidas_valor_reais_total",
        "Soma em reais das intenções de doação aceitas pela API.");

    private static readonly Counter DoacoesRecusadas = Metrics.CreateCounter(
        "conexao_doacoes_recusadas_total",
        "Intenções de doação recusadas por regra de negócio, pelo status da campanha.",
        "status_campanha");

    public void CampanhaCriada() => CampanhasCriadas.Inc();

    public void CampanhaAtualizada(string status) => CampanhasAtualizadas.WithLabels(status).Inc();

    public void DoacaoRecebida(decimal valor)
    {
        DoacoesRecebidas.Inc();
        ValorDoacoesRecebidas.Inc((double)valor);
    }

    public void DoacaoRecusada(string motivo) => DoacoesRecusadas.WithLabels(motivo).Inc();
}
