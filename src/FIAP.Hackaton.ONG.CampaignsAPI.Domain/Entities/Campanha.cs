using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Common;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;

public sealed class Campanha
{
    public const int TituloMaxLength = 150;
    public const int DescricaoMaxLength = 4000;

    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public DateTime DataInicio { get; private set; }
    public DateTime DataFim { get; private set; }
    public decimal MetaFinanceira { get; private set; }
    public StatusCampanha Status { get; private set; }
    public decimal ValorArrecadado { get; private set; }
    public int TotalDoacoes { get; private set; }
    public string CriadaPor { get; private set; } = string.Empty;
    public DateTime CriadaEm { get; private set; }
    public DateTime AtualizadaEm { get; private set; }

    public decimal PercentualAtingido =>
        MetaFinanceira <= 0 ? 0 : Math.Round(ValorArrecadado / MetaFinanceira * 100, 2, MidpointRounding.AwayFromZero);

    private Campanha()
    {
    }

    public static Campanha Criar(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status,
        string criadaPor,
        DateTime agora)
    {
        var inicio = dataInicio.ParaUtc();
        var fim = dataFim.ParaUtc();

        ValidarDados(titulo, descricao, inicio, fim, metaFinanceira, status);

        if (fim < agora)
            throw new DomainException("A data de término da campanha não pode estar no passado.");

        return new Campanha
        {
            Id = Guid.NewGuid(),
            Titulo = titulo.Trim(),
            Descricao = descricao.Trim(),
            DataInicio = inicio,
            DataFim = fim,
            MetaFinanceira = metaFinanceira,
            Status = status,
            ValorArrecadado = 0,
            TotalDoacoes = 0,
            CriadaPor = criadaPor,
            CriadaEm = agora,
            AtualizadaEm = agora
        };
    }

    public static Campanha Restaurar(
        Guid id,
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status,
        decimal valorArrecadado,
        int totalDoacoes,
        string criadaPor,
        DateTime criadaEm,
        DateTime atualizadaEm) => new()
    {
        Id = id,
        Titulo = titulo,
        Descricao = descricao,
        DataInicio = dataInicio.ParaUtc(),
        DataFim = dataFim.ParaUtc(),
        MetaFinanceira = metaFinanceira,
        Status = status,
        ValorArrecadado = valorArrecadado,
        TotalDoacoes = totalDoacoes,
        CriadaPor = criadaPor,
        CriadaEm = criadaEm.ParaUtc(),
        AtualizadaEm = atualizadaEm.ParaUtc()
    };

    public void Atualizar(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status,
        DateTime agora)
    {
        var inicio = dataInicio.ParaUtc();
        var fim = dataFim.ParaUtc();

        ValidarDados(titulo, descricao, inicio, fim, metaFinanceira, status);

        if (status == StatusCampanha.Ativa && fim < agora)
            throw new DomainException("Uma campanha ativa não pode ter data de término no passado.");

        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        DataInicio = inicio;
        DataFim = fim;
        MetaFinanceira = metaFinanceira;
        Status = status;
        AtualizadaEm = agora;
    }

    public void AlterarStatus(StatusCampanha status, DateTime agora)
    {
        if (!Enum.IsDefined(status))
            throw new DomainException("Status de campanha inválido.");

        if (status == StatusCampanha.Ativa && DataFim < agora)
            throw new DomainException("Não é possível reativar uma campanha cuja data de término já passou.");

        Status = status;
        AtualizadaEm = agora;
    }

    public string? MotivoRecusaDoacao(DateTime agora) => this switch
    {
        { Status: StatusCampanha.Cancelada } => "A campanha foi cancelada e não aceita doações.",
        { Status: StatusCampanha.Concluida } => "A campanha está encerrada e não aceita doações.",
        _ when DataFim < agora => "A campanha está encerrada e não aceita doações.",
        _ when DataInicio > agora => "A campanha ainda não começou a receber doações.",
        _ => null
    };

    private static void ValidarDados(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new DomainException("O título da campanha é obrigatório.");

        if (titulo.Trim().Length > TituloMaxLength)
            throw new DomainException($"O título da campanha deve ter no máximo {TituloMaxLength} caracteres.");

        if (string.IsNullOrWhiteSpace(descricao))
            throw new DomainException("A descrição da campanha é obrigatória.");

        if (descricao.Trim().Length > DescricaoMaxLength)
            throw new DomainException($"A descrição da campanha deve ter no máximo {DescricaoMaxLength} caracteres.");

        if (metaFinanceira <= 0)
            throw new DomainException("A meta financeira deve ser maior que zero.");

        if (dataFim <= dataInicio)
            throw new DomainException("A data de término deve ser posterior à data de início.");

        if (!Enum.IsDefined(status))
            throw new DomainException("Status de campanha inválido.");
    }
}
