using System.ComponentModel.DataAnnotations;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;

public sealed record CriarCampanhaRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(Campanha.TituloMaxLength)]
    public string Titulo { get; init; } = string.Empty;

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(Campanha.DescricaoMaxLength)]
    public string Descricao { get; init; } = string.Empty;

    [Required]
    public DateTime DataInicio { get; init; }

    [Required]
    public DateTime DataFim { get; init; }

    [Required]
    public decimal MetaFinanceira { get; init; }

    public StatusCampanha Status { get; init; } = StatusCampanha.Ativa;
}

public sealed record AtualizarCampanhaRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [StringLength(Campanha.TituloMaxLength)]
    public string Titulo { get; init; } = string.Empty;

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(Campanha.DescricaoMaxLength)]
    public string Descricao { get; init; } = string.Empty;

    [Required]
    public DateTime DataInicio { get; init; }

    [Required]
    public DateTime DataFim { get; init; }

    [Required]
    public decimal MetaFinanceira { get; init; }

    [Required]
    public StatusCampanha Status { get; init; }
}

public sealed record AlterarStatusCampanhaRequest
{
    [Required]
    public StatusCampanha Status { get; init; }
}

public sealed record CampanhaResponse(
    Guid Id,
    string Titulo,
    string Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    decimal MetaFinanceira,
    StatusCampanha Status,
    decimal ValorArrecadado,
    int TotalDoacoes,
    decimal PercentualAtingido,
    DateTime CriadaEm,
    DateTime AtualizadaEm);

public sealed record CampanhaTransparenciaResponse(
    Guid Id,
    string Titulo,
    decimal MetaFinanceira,
    decimal ValorTotalArrecadado,
    decimal PercentualAtingido,
    int TotalDoacoes,
    DateTime DataFim);
