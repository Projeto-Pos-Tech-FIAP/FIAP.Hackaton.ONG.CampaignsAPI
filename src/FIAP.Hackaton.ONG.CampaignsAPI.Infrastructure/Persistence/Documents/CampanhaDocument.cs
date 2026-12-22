using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Outbox;
using MongoDB.Bson.Serialization.Attributes;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;

public sealed class CampanhaDocument
{
    [BsonId]
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }
    public decimal MetaFinanceira { get; set; }
    public StatusCampanha Status { get; set; }
    public decimal ValorArrecadado { get; set; }
    public int TotalDoacoes { get; set; }
    public string CriadaPor { get; set; } = string.Empty;
    public DateTime CriadaEm { get; set; }
    public DateTime AtualizadaEm { get; set; }
    public List<OutboxEntry> Outbox { get; set; } = [];

    public static CampanhaDocument FromDomain(Campanha campanha) => new()
    {
        Id = campanha.Id,
        Titulo = campanha.Titulo,
        Descricao = campanha.Descricao,
        DataInicio = campanha.DataInicio,
        DataFim = campanha.DataFim,
        MetaFinanceira = campanha.MetaFinanceira,
        Status = campanha.Status,
        ValorArrecadado = campanha.ValorArrecadado,
        TotalDoacoes = campanha.TotalDoacoes,
        CriadaPor = campanha.CriadaPor,
        CriadaEm = campanha.CriadaEm,
        AtualizadaEm = campanha.AtualizadaEm
    };

    public Campanha ToDomain() => Campanha.Restaurar(
        Id,
        Titulo,
        Descricao,
        DataInicio,
        DataFim,
        MetaFinanceira,
        Status,
        ValorArrecadado,
        TotalDoacoes,
        CriadaPor,
        CriadaEm,
        AtualizadaEm);
}
