using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Mappings;

public static class CampanhaMappings
{
    public static CampanhaResponse ToResponse(this Campanha campanha) => new(
        campanha.Id,
        campanha.Titulo,
        campanha.Descricao,
        campanha.DataInicio,
        campanha.DataFim,
        campanha.MetaFinanceira,
        campanha.Status,
        campanha.ValorArrecadado,
        campanha.TotalDoacoes,
        campanha.PercentualAtingido,
        campanha.CriadaEm,
        campanha.AtualizadaEm);

    public static CampanhaTransparenciaResponse ToTransparencia(this Campanha campanha) => new(
        campanha.Id,
        campanha.Titulo,
        campanha.MetaFinanceira,
        campanha.ValorArrecadado,
        campanha.PercentualAtingido,
        campanha.TotalDoacoes,
        campanha.DataFim);

    public static CampanhaCriadaEvent ToCriadaEvent(this Campanha campanha, string? correlationId) => new()
    {
        CampanhaId = campanha.Id,
        Titulo = campanha.Titulo,
        Descricao = campanha.Descricao,
        DataInicio = campanha.DataInicio,
        DataFim = campanha.DataFim,
        MetaFinanceira = campanha.MetaFinanceira,
        Status = campanha.Status.ToString(),
        CorrelationId = correlationId
    };

    public static CampanhaAtualizadaEvent ToAtualizadaEvent(this Campanha campanha, string? correlationId) => new()
    {
        CampanhaId = campanha.Id,
        Titulo = campanha.Titulo,
        Descricao = campanha.Descricao,
        DataInicio = campanha.DataInicio,
        DataFim = campanha.DataFim,
        MetaFinanceira = campanha.MetaFinanceira,
        Status = campanha.Status.ToString(),
        CorrelationId = correlationId
    };
}
