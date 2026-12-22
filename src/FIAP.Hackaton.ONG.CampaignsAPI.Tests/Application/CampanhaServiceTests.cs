using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Services;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Application;

public class CampanhaServiceTests
{
    private static readonly DateTime Agora = CampanhaBuilder.Agora;

    private readonly Mock<ICampanhaRepository> _repository = new();
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly Mock<ICampaignsMetrics> _metrics = new();
    private readonly CampanhaService _service;

    public CampanhaServiceTests()
    {
        _service = new CampanhaService(
            _repository.Object,
            _publisher.Object,
            _metrics.Object,
            new FixedTimeProvider(Agora),
            NullLogger<CampanhaService>.Instance);
    }

    private static CriarCampanhaRequest RequestValido() => new()
    {
        Titulo = "Material Escolar 2027",
        Descricao = "Kits escolares para 120 crianças",
        DataInicio = Agora,
        DataFim = Agora.AddDays(45),
        MetaFinanceira = 12_000m
    };

    [Fact]
    public async Task CriarAsync_ComDadosValidos_DevePersistirEPublicarCampanhaCriadaEvent()
    {
        var resposta = await _service.CriarAsync(RequestValido(), "gestor-1", "corr-1", CancellationToken.None);

        resposta.Titulo.Should().Be("Material Escolar 2027");
        resposta.Status.Should().Be(StatusCampanha.Ativa);
        resposta.ValorArrecadado.Should().Be(0);

        _repository.Verify(r => r.AdicionarAsync(It.Is<Campanha>(c => c.Id == resposta.Id), It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(
                It.Is<CampanhaCriadaEvent>(e => e.CampanhaId == resposta.Id && e.Status == "Ativa" && e.CorrelationId == "corr-1"),
                RoutingKeys.CampanhaCriada,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _metrics.Verify(m => m.CampanhaCriada(), Times.Once);
    }

    [Fact]
    public async Task CriarAsync_FalhaAoPublicarEvento_DeveManterACampanhaCriada()
    {
        _publisher
            .Setup(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EventPublishException("broker fora", new Exception()));

        var resposta = await _service.CriarAsync(RequestValido(), "gestor-1", null, CancellationToken.None);

        resposta.Id.Should().NotBeEmpty();
        _repository.Verify(r => r.AdicionarAsync(It.IsAny<Campanha>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CriarAsync_ComDataFimNoPassado_NaoDevePersistirNemPublicar()
    {
        var request = RequestValido() with { DataInicio = Agora.AddDays(-20), DataFim = Agora.AddDays(-2) };

        var acao = () => _service.CriarAsync(request, "gestor-1", null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
        _repository.Verify(r => r.AdicionarAsync(It.IsAny<Campanha>(), It.IsAny<CancellationToken>()), Times.Never);
        _publisher.Verify(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CriarAsync_ComMetaZero_DeveLancarDomainException()
    {
        var acao = () => _service.CriarAsync(RequestValido() with { MetaFinanceira = 0 }, "gestor-1", null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task AtualizarAsync_CampanhaInexistente_DeveLancarNotFound()
    {
        _repository.Setup(r => r.ObterPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campanha?)null);

        var acao = () => _service.AtualizarAsync(Guid.NewGuid(), new AtualizarCampanhaRequest
        {
            Titulo = "x",
            Descricao = "y",
            DataInicio = Agora,
            DataFim = Agora.AddDays(1),
            MetaFinanceira = 10,
            Status = StatusCampanha.Ativa
        }, null, CancellationToken.None);

        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task AtualizarAsync_DevePersistirEPublicarCampanhaAtualizadaEvent()
    {
        var existente = CampanhaBuilder.Nova().ComArrecadado(300m).Build();
        _repository.Setup(r => r.ObterPorIdAsync(existente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        var resposta = await _service.AtualizarAsync(existente.Id, new AtualizarCampanhaRequest
        {
            Titulo = "Natal Solidário 2026",
            Descricao = "Brinquedos e cestas",
            DataInicio = existente.DataInicio,
            DataFim = existente.DataFim,
            MetaFinanceira = 15_000m,
            Status = StatusCampanha.Ativa
        }, null, CancellationToken.None);

        resposta.MetaFinanceira.Should().Be(15_000m);
        resposta.ValorArrecadado.Should().Be(300m);
        _repository.Verify(r => r.AtualizarAsync(existente, It.IsAny<CancellationToken>()), Times.Once);
        _publisher.Verify(p => p.PublicarAsync(
                It.Is<CampanhaAtualizadaEvent>(e => e.CampanhaId == existente.Id && e.MetaFinanceira == 15_000m),
                RoutingKeys.CampanhaAtualizada,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AlterarStatusAsync_ParaCancelada_DevePublicarEventoComNovoStatus()
    {
        var existente = CampanhaBuilder.Nova().Build();
        _repository.Setup(r => r.ObterPorIdAsync(existente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        var resposta = await _service.AlterarStatusAsync(existente.Id, StatusCampanha.Cancelada, null, CancellationToken.None);

        resposta.Status.Should().Be(StatusCampanha.Cancelada);
        _publisher.Verify(p => p.PublicarAsync(
                It.Is<CampanhaAtualizadaEvent>(e => e.Status == "Cancelada"),
                RoutingKeys.CampanhaAtualizada,
                It.IsAny<CancellationToken>()),
            Times.Once);
        _metrics.Verify(m => m.CampanhaAtualizada("Cancelada"), Times.Once);
    }

    [Fact]
    public async Task ListarTransparenciaAsync_DeveRetornarApenasAtivasOrdenadasPeloFim()
    {
        var terminaDepois = CampanhaBuilder.Nova().ComTitulo("B").ComPeriodo(Agora.AddDays(-1), Agora.AddDays(40)).ComArrecadado(100).Build();
        var terminaAntes = CampanhaBuilder.Nova().ComTitulo("A").ComPeriodo(Agora.AddDays(-1), Agora.AddDays(5)).ComArrecadado(50).Build();
        var cancelada = CampanhaBuilder.Nova().ComTitulo("C").ComStatus(StatusCampanha.Cancelada).Build();

        _repository.Setup(r => r.ListarAsync(StatusCampanha.Ativa, It.IsAny<CancellationToken>()))
            .ReturnsAsync([terminaDepois, terminaAntes, cancelada]);

        var resultado = await _service.ListarTransparenciaAsync(CancellationToken.None);

        resultado.Select(c => c.Titulo).Should().Equal("A", "B");
        resultado[0].ValorTotalArrecadado.Should().Be(50);
        resultado[0].MetaFinanceira.Should().Be(10_000m);
    }

    [Fact]
    public async Task ObterTransparenciaAsync_CampanhaNaoAtiva_DeveLancarNotFound()
    {
        var cancelada = CampanhaBuilder.Nova().ComStatus(StatusCampanha.Cancelada).Build();
        _repository.Setup(r => r.ObterPorIdAsync(cancelada.Id, It.IsAny<CancellationToken>())).ReturnsAsync(cancelada);

        var acao = () => _service.ObterTransparenciaAsync(cancelada.Id, CancellationToken.None);

        await acao.Should().ThrowAsync<NotFoundException>();
    }
}
