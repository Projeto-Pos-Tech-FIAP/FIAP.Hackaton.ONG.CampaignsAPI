using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Tests.Support;
using FluentAssertions;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Domain;

public class CampanhaTests
{
    private static readonly DateTime Agora = CampanhaBuilder.Agora;

    private static Campanha CriarValida(
        DateTime? inicio = null,
        DateTime? fim = null,
        decimal meta = 5_000m,
        StatusCampanha status = StatusCampanha.Ativa,
        string titulo = "Inverno Quentinho",
        string descricao = "Arrecadação de agasalhos") =>
        Campanha.Criar(titulo, descricao, inicio ?? Agora, fim ?? Agora.AddDays(30), meta, status, "gestor-1", Agora);

    [Fact]
    public void Criar_ComDadosValidos_DeveIniciarSemArrecadacao()
    {
        var campanha = CriarValida();

        campanha.Id.Should().NotBeEmpty();
        campanha.Status.Should().Be(StatusCampanha.Ativa);
        campanha.ValorArrecadado.Should().Be(0);
        campanha.TotalDoacoes.Should().Be(0);
        campanha.CriadaPor.Should().Be("gestor-1");
        campanha.CriadaEm.Should().Be(Agora);
    }

    [Fact]
    public void Criar_ComDataFimNoPassado_DeveLancarDomainException()
    {
        var acao = () => CriarValida(inicio: Agora.AddDays(-30), fim: Agora.AddDays(-1));

        acao.Should().Throw<DomainException>().WithMessage("*data de término*passado*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1500.50)]
    public void Criar_ComMetaMenorOuIgualAZero_DeveLancarDomainException(decimal meta)
    {
        var acao = () => CriarValida(meta: meta);

        acao.Should().Throw<DomainException>().WithMessage("*meta financeira deve ser maior que zero*");
    }

    [Fact]
    public void Criar_ComDataFimAnteriorAoInicio_DeveLancarDomainException()
    {
        var acao = () => CriarValida(inicio: Agora.AddDays(10), fim: Agora.AddDays(5));

        acao.Should().Throw<DomainException>().WithMessage("*posterior à data de início*");
    }

    [Theory]
    [InlineData("", "descricao")]
    [InlineData("   ", "descricao")]
    [InlineData("titulo", "")]
    public void Criar_SemTituloOuDescricao_DeveLancarDomainException(string titulo, string descricao)
    {
        var acao = () => CriarValida(titulo: titulo, descricao: descricao);

        acao.Should().Throw<DomainException>();
    }

    [Fact]
    public void Criar_ComTituloMaiorQueOLimite_DeveLancarDomainException()
    {
        var acao = () => CriarValida(titulo: new string('a', Campanha.TituloMaxLength + 1));

        acao.Should().Throw<DomainException>().WithMessage("*no máximo*");
    }

    [Fact]
    public void Criar_ComDatasSemFusoHorario_DeveConsiderarUtc()
    {
        var inicio = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Unspecified);
        var fim = new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Unspecified);

        var campanha = CriarValida(inicio: inicio, fim: fim);

        campanha.DataInicio.Kind.Should().Be(DateTimeKind.Utc);
        campanha.DataFim.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Atualizar_DeveAlterarDadosEditaveisSemMexerNoValorArrecadado()
    {
        var campanha = CampanhaBuilder.Nova().ComArrecadado(750m).Build();

        campanha.Atualizar("Novo título", "Nova descrição", Agora.AddDays(-1), Agora.AddDays(60), 20_000m, StatusCampanha.Ativa, Agora);

        campanha.Titulo.Should().Be("Novo título");
        campanha.MetaFinanceira.Should().Be(20_000m);
        campanha.ValorArrecadado.Should().Be(750m);
        campanha.AtualizadaEm.Should().Be(Agora);
    }

    [Fact]
    public void Atualizar_CampanhaAtivaComFimNoPassado_DeveLancarDomainException()
    {
        var campanha = CampanhaBuilder.Nova().Build();

        var acao = () => campanha.Atualizar("Título", "Descrição", Agora.AddDays(-30), Agora.AddDays(-1), 1000m, StatusCampanha.Ativa, Agora);

        acao.Should().Throw<DomainException>();
    }

    [Fact]
    public void Atualizar_CampanhaConcluidaComFimNoPassado_DevePermitir()
    {
        var campanha = CampanhaBuilder.Nova().Build();

        campanha.Atualizar("Título", "Descrição", Agora.AddDays(-30), Agora.AddDays(-1), 1000m, StatusCampanha.Concluida, Agora);

        campanha.Status.Should().Be(StatusCampanha.Concluida);
    }

    [Fact]
    public void AlterarStatus_ReativarCampanhaVencida_DeveLancarDomainException()
    {
        var campanha = CampanhaBuilder.Nova()
            .ComPeriodo(Agora.AddDays(-30), Agora.AddDays(-1))
            .ComStatus(StatusCampanha.Concluida)
            .Build();

        var acao = () => campanha.AlterarStatus(StatusCampanha.Ativa, Agora);

        acao.Should().Throw<DomainException>().WithMessage("*reativar*");
    }

    [Fact]
    public void AlterarStatus_ParaCancelada_DeveAtualizarStatus()
    {
        var campanha = CampanhaBuilder.Nova().Build();

        campanha.AlterarStatus(StatusCampanha.Cancelada, Agora);

        campanha.Status.Should().Be(StatusCampanha.Cancelada);
    }

    [Fact]
    public void MotivoRecusaDoacao_CampanhaAtivaDentroDoPeriodo_DeveSerNulo()
    {
        CampanhaBuilder.Nova().Build().MotivoRecusaDoacao(Agora).Should().BeNull();
    }

    [Theory]
    [InlineData(StatusCampanha.Cancelada, "*cancelada*")]
    [InlineData(StatusCampanha.Concluida, "*encerrada*")]
    public void MotivoRecusaDoacao_CampanhaCanceladaOuConcluida_DeveExplicarMotivo(StatusCampanha status, string padrao)
    {
        var motivo = CampanhaBuilder.Nova().ComStatus(status).Build().MotivoRecusaDoacao(Agora);

        motivo.Should().Match(padrao);
    }

    [Fact]
    public void MotivoRecusaDoacao_CampanhaAtivaComPrazoVencido_DeveConsiderarEncerrada()
    {
        var campanha = CampanhaBuilder.Nova().ComPeriodo(Agora.AddDays(-30), Agora.AddMinutes(-1)).Build();

        campanha.MotivoRecusaDoacao(Agora).Should().Match("*encerrada*");
    }

    [Fact]
    public void MotivoRecusaDoacao_CampanhaQueAindaNaoComecou_DeveRecusar()
    {
        var campanha = CampanhaBuilder.Nova().ComPeriodo(Agora.AddDays(1), Agora.AddDays(30)).Build();

        campanha.MotivoRecusaDoacao(Agora).Should().Match("*ainda não começou*");
    }

    [Theory]
    [InlineData(10_000, 2_500, 25)]
    [InlineData(3_000, 1_000, 33.33)]
    [InlineData(1_000, 1_500, 150)]
    public void PercentualAtingido_DeveSerCalculadoSobreAMeta(decimal meta, decimal arrecadado, decimal esperado)
    {
        var campanha = CampanhaBuilder.Nova().ComMeta(meta).ComArrecadado(arrecadado).Build();

        campanha.PercentualAtingido.Should().Be(esperado);
    }
}
