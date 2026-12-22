using System.Text;
using System.Text.Json;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Mappings;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Documents;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Repositories;
using FIAP.Hackaton.ONG.CampaignsAPI.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Integration;

[Collection(MongoCollection.Nome)]
public class OutboxIntegrationTests
{
    private static readonly DateTime Agora = DateTime.UtcNow;

    private readonly MongoFixture _mongo;

    public OutboxIntegrationTests(MongoFixture mongo)
    {
        _mongo = mongo;
    }

    private sealed class PublisherFake : IMensagemPublisher
    {
        public List<MensagemSaida> Publicadas { get; } = [];
        public Exception? Falha { get; set; }

        public Task PublicarBrutoAsync(MensagemSaida mensagem, CancellationToken cancellationToken)
        {
            if (Falha is not null)
                throw Falha;
            Publicadas.Add(mensagem);
            return Task.CompletedTask;
        }
    }

    private (MongoDbContext Contexto, CampanhaRepository Repositorio, OutboxRelay Relay, PublisherFake Publisher) Montar()
    {
        var contexto = _mongo.NovoContexto();
        var sinal = new OutboxSinal();
        var publisher = new PublisherFake();
        var topologia = new RabbitMqTopologyState();
        topologia.MarcarPronta();
        return (
            contexto,
            new CampanhaRepository(contexto, sinal),
            new OutboxRelay(contexto, publisher, sinal, topologia, NullLogger<OutboxRelay>.Instance),
            publisher);
    }

    private static Campanha NovaCampanha() =>
        Campanha.Criar("Natal Solidário", "Brinquedos", Agora.AddDays(-1), Agora.AddDays(30), 10_000m, StatusCampanha.Ativa, "gestor-1", Agora);

    private static async Task<List<OutboxEntry>> OutboxDe(MongoDbContext contexto, Guid id) =>
        (await contexto.Campanhas.Find(d => d.Id == id).FirstAsync()).Outbox;

    [SkippableFact]
    public async Task Adicionar_DeveGravarCampanhaEEventoNaMesmaOperacao()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, _, _) = Montar();
        var campanha = NovaCampanha();
        var evento = campanha.ToCriadaEvent("corr-1");

        await repositorio.AdicionarAsync(campanha, evento, RoutingKeys.CampanhaCriada, CancellationToken.None);

        var outbox = await OutboxDe(contexto, campanha.Id);
        outbox.Should().ContainSingle();
        outbox[0].Id.Should().Be(evento.EventId);
        outbox[0].RoutingKey.Should().Be(RoutingKeys.CampanhaCriada);
        outbox[0].Tipo.Should().Be(nameof(CampanhaCriadaEvent));
        outbox[0].CorrelationId.Should().Be("corr-1");
    }

    [SkippableFact]
    public async Task Relay_DevePublicarEventosPendentesEmOrdemERemoverDoOutbox()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, relay, publisher) = Montar();
        var campanha = NovaCampanha();
        var criada = campanha.ToCriadaEvent("corr-1");
        await repositorio.AdicionarAsync(campanha, criada, RoutingKeys.CampanhaCriada, CancellationToken.None);
        campanha.AlterarStatus(StatusCampanha.Cancelada, Agora);
        var atualizada = campanha.ToAtualizadaEvent("corr-2");
        await repositorio.AtualizarAsync(campanha, atualizada, RoutingKeys.CampanhaAtualizada, CancellationToken.None);

        var publicados = await relay.PublicarPendentesAsync(CancellationToken.None);

        publicados.Should().Be(2);
        publisher.Publicadas.Select(m => m.MessageId).Should().Equal(criada.EventId, atualizada.EventId);
        publisher.Publicadas.Select(m => m.RoutingKey).Should().Equal(RoutingKeys.CampanhaCriada, RoutingKeys.CampanhaAtualizada);

        var corpo = JsonDocument.Parse(Encoding.UTF8.GetString(publisher.Publicadas[1].Corpo.Span)).RootElement;
        corpo.GetProperty("campanhaId").GetGuid().Should().Be(campanha.Id);
        corpo.GetProperty("status").GetString().Should().Be("Cancelada");

        (await OutboxDe(contexto, campanha.Id)).Should().BeEmpty();
        (await relay.PublicarPendentesAsync(CancellationToken.None)).Should().Be(0);
    }

    [SkippableFact]
    public async Task Relay_ComBrokerIndisponivel_DeveManterOEventoPendente()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, relay, publisher) = Montar();
        var campanha = NovaCampanha();
        await repositorio.AdicionarAsync(campanha, campanha.ToCriadaEvent(null), RoutingKeys.CampanhaCriada, CancellationToken.None);
        publisher.Falha = new InvalidOperationException("broker fora");

        var acao = () => relay.PublicarPendentesAsync(CancellationToken.None);

        await acao.Should().ThrowAsync<InvalidOperationException>();
        (await OutboxDe(contexto, campanha.Id)).Should().ContainSingle();

        publisher.Falha = null;
        (await relay.PublicarPendentesAsync(CancellationToken.None)).Should().Be(1);
        (await OutboxDe(contexto, campanha.Id)).Should().BeEmpty();
    }

    [SkippableFact]
    public async Task Atualizar_NaoDeveSobrescreverOValorCreditadoPeloWorker()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, _, _) = Montar();
        var campanha = NovaCampanha();
        await repositorio.AdicionarAsync(campanha, campanha.ToCriadaEvent(null), RoutingKeys.CampanhaCriada, CancellationToken.None);

        await contexto.Campanhas.UpdateOneAsync(
            d => d.Id == campanha.Id,
            Builders<CampanhaDocument>.Update.Inc(d => d.ValorArrecadado, 450m).Inc(d => d.TotalDoacoes, 3));

        campanha.Atualizar("Natal 2026", "Mais brinquedos", campanha.DataInicio, campanha.DataFim, 20_000m, StatusCampanha.Ativa, Agora);
        await repositorio.AtualizarAsync(campanha, campanha.ToAtualizadaEvent(null), RoutingKeys.CampanhaAtualizada, CancellationToken.None);

        var salva = await repositorio.ObterPorIdAsync(campanha.Id, CancellationToken.None);
        salva!.Titulo.Should().Be("Natal 2026");
        salva.MetaFinanceira.Should().Be(20_000m);
        salva.ValorArrecadado.Should().Be(450m);
        salva.TotalDoacoes.Should().Be(3);
        (await OutboxDe(contexto, campanha.Id)).Should().HaveCount(2);
    }

    [SkippableFact]
    public async Task ListarAtivas_DeveIgnorarCamposDoOutboxEDoWorker()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (contexto, repositorio, _, _) = Montar();
        var ativa = NovaCampanha();
        await repositorio.AdicionarAsync(ativa, ativa.ToCriadaEvent(null), RoutingKeys.CampanhaCriada, CancellationToken.None);
        await contexto.Database.GetCollection<MongoDB.Bson.BsonDocument>(MongoDbContext.CampanhasCollection).UpdateOneAsync(
            new MongoDB.Bson.BsonDocument("_id", new MongoDB.Bson.BsonBinaryData(ativa.Id, MongoDB.Bson.GuidRepresentation.Standard)),
            new MongoDB.Bson.BsonDocument("$push", new MongoDB.Bson.BsonDocument("doacoesProcessadas", new MongoDB.Bson.BsonBinaryData(Guid.NewGuid(), MongoDB.Bson.GuidRepresentation.Standard))));

        var ativas = await repositorio.ListarAsync(StatusCampanha.Ativa, CancellationToken.None);

        ativas.Should().ContainSingle().Which.Id.Should().Be(ativa.Id);
    }
}
