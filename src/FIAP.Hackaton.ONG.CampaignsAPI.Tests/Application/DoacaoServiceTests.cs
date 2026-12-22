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

public class DoacaoServiceTests
{
    private static readonly DateTime Agora = CampanhaBuilder.Agora;
    private static readonly UsuarioAutenticado Doador = new("doador-42", "Maria Souza", "maria@email.com");

    private readonly Mock<ICampanhaRepository> _repository = new();
    private readonly Mock<IEventPublisher> _publisher = new();
    private readonly Mock<ICampaignsMetrics> _metrics = new();
    private readonly DoacaoService _service;

    public DoacaoServiceTests()
    {
        _service = new DoacaoService(
            _repository.Object,
            _publisher.Object,
            _metrics.Object,
            new FixedTimeProvider(Agora),
            NullLogger<DoacaoService>.Instance);
    }

    private Campanha ComCampanha(Campanha campanha)
    {
        _repository.Setup(r => r.ObterPorIdAsync(campanha.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campanha);
        return campanha;
    }

    [Fact]
    public async Task RegistrarIntencaoAsync_CampanhaAtiva_DevePublicarDoacaoRecebidaEventSemAlterarCampanha()
    {
        var campanha = ComCampanha(CampanhaBuilder.Nova().Build());
        DoacaoRecebidaEvent? publicado = null;
        _publisher
            .Setup(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), RoutingKeys.DoacaoRecebida, It.IsAny<CancellationToken>()))
            .Callback<IntegrationEvent, string, CancellationToken>((e, _, _) => publicado = (DoacaoRecebidaEvent)e)
            .Returns(Task.CompletedTask);

        var resposta = await _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = campanha.Id, ValorDoacao = 150.75m }, Doador, "corr-9", CancellationToken.None);

        resposta.Status.Should().Be("Recebida");
        resposta.ValorDoacao.Should().Be(150.75m);
        resposta.IdCampanha.Should().Be(campanha.Id);

        publicado.Should().NotBeNull();
        publicado!.DoacaoId.Should().Be(resposta.IdDoacao);
        publicado.CampanhaId.Should().Be(campanha.Id);
        publicado.CampanhaTitulo.Should().Be(campanha.Titulo);
        publicado.DoadorId.Should().Be("doador-42");
        publicado.DoadorNome.Should().Be("Maria Souza");
        publicado.Valor.Should().Be(150.75m);
        publicado.RecebidaEm.Should().Be(Agora);
        publicado.CorrelationId.Should().Be("corr-9");

        campanha.ValorArrecadado.Should().Be(0);
        _repository.Verify(r => r.AtualizarAsync(It.IsAny<Campanha>(), It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Verify(m => m.DoacaoRecebida(150.75m), Times.Once);
    }

    [Fact]
    public async Task RegistrarIntencaoAsync_BrokerIndisponivel_DevePropagarFalha()
    {
        var campanha = ComCampanha(CampanhaBuilder.Nova().Build());
        _publisher
            .Setup(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new EventPublishException("broker fora", new Exception()));

        var acao = () => _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = campanha.Id, ValorDoacao = 10m }, Doador, null, CancellationToken.None);

        await acao.Should().ThrowAsync<EventPublishException>();
        _metrics.Verify(m => m.DoacaoRecebida(It.IsAny<decimal>()), Times.Never);
    }

    [Theory]
    [InlineData(StatusCampanha.Cancelada)]
    [InlineData(StatusCampanha.Concluida)]
    public async Task RegistrarIntencaoAsync_CampanhaEncerradaOuCancelada_DeveRecusarSemPublicar(StatusCampanha status)
    {
        var campanha = ComCampanha(CampanhaBuilder.Nova().ComStatus(status).Build());

        var acao = () => _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = campanha.Id, ValorDoacao = 50m }, Doador, null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
        _publisher.Verify(p => p.PublicarAsync(It.IsAny<IntegrationEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _metrics.Verify(m => m.DoacaoRecusada(status.ToString()), Times.Once);
    }

    [Fact]
    public async Task RegistrarIntencaoAsync_CampanhaComPrazoVencido_DeveRecusar()
    {
        var campanha = ComCampanha(CampanhaBuilder.Nova().ComPeriodo(Agora.AddDays(-40), Agora.AddDays(-1)).Build());

        var acao = () => _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = campanha.Id, ValorDoacao = 50m }, Doador, null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>().WithMessage("*encerrada*");
    }

    [Fact]
    public async Task RegistrarIntencaoAsync_CampanhaInexistente_DeveLancarNotFound()
    {
        _repository.Setup(r => r.ObterPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Campanha?)null);

        var acao = () => _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = Guid.NewGuid(), ValorDoacao = 10m }, Doador, null, CancellationToken.None);

        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(10.555)]
    [InlineData(1_000_000.01)]
    public async Task RegistrarIntencaoAsync_ValorInvalido_DeveRecusarAntesDeConsultarCampanha(decimal valor)
    {
        var acao = () => _service.RegistrarIntencaoAsync(
            new CriarDoacaoRequest { IdCampanha = Guid.NewGuid(), ValorDoacao = valor }, Doador, null, CancellationToken.None);

        await acao.Should().ThrowAsync<DomainException>();
        _repository.Verify(r => r.ObterPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
