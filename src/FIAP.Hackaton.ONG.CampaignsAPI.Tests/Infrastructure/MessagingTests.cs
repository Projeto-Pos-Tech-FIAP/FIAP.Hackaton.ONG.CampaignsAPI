using System.Text.Json;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Messaging;
using FluentAssertions;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Infrastructure;

public class MessagingTests
{
    [Fact]
    public void Serializar_DoacaoRecebidaEvent_DeveUsarCamelCaseEOTipoConcreto()
    {
        var evento = new DoacaoRecebidaEvent
        {
            DoacaoId = Guid.NewGuid(),
            CampanhaId = Guid.NewGuid(),
            CampanhaTitulo = "Natal",
            DoadorId = "d-1",
            DoadorNome = "Ana",
            DoadorEmail = "ana@email.com",
            Valor = 99.9m,
            RecebidaEm = DateTime.UtcNow,
            CorrelationId = "c-1"
        };

        var json = JsonDocument.Parse(MessageSerializer.Serializar(evento)).RootElement;

        json.GetProperty("doacaoId").GetGuid().Should().Be(evento.DoacaoId);
        json.GetProperty("campanhaId").GetGuid().Should().Be(evento.CampanhaId);
        json.GetProperty("valor").GetDecimal().Should().Be(99.9m);
        json.GetProperty("eventId").GetGuid().Should().Be(evento.EventId);
        json.GetProperty("correlationId").GetString().Should().Be("c-1");
    }

    [Fact]
    public void Desserializar_DeveReconstruirOEvento()
    {
        var original = new CampanhaCriadaEvent
        {
            CampanhaId = Guid.NewGuid(),
            Titulo = "Inverno",
            Descricao = "Agasalhos",
            DataInicio = DateTime.UtcNow,
            DataFim = DateTime.UtcNow.AddDays(10),
            MetaFinanceira = 500m,
            Status = "Ativa"
        };

        var copia = MessageSerializer.Desserializar<CampanhaCriadaEvent>(MessageSerializer.Serializar(original));

        copia.Should().BeEquivalentTo(original);
    }

    [Fact]
    public void Topologia_FilaDoWorker_DeveReceberApenasDoacaoRecebida()
    {
        var fila = RabbitMqTopology.Filas.Single(f => f.Fila == RabbitMqTopology.FilaDonationWorker);

        fila.RoutingKeys.Should().Equal(RoutingKeys.DoacaoRecebida);
    }

    [Fact]
    public void Topologia_FilaDoBff_DeveReceberEventosDeCampanhaDoadorEDoacao()
    {
        var fila = RabbitMqTopology.Filas.Single(f => f.Fila == RabbitMqTopology.FilaBffDashboard);

        fila.RoutingKeys.Should().Contain([
            RoutingKeys.CampanhaCriada,
            RoutingKeys.CampanhaAtualizada,
            RoutingKeys.DoadorCadastrado,
            RoutingKeys.DoacaoProcessada
        ]);
        RabbitMqTopology.FilaDeadLetter(fila.Fila).Should().Be("bff.dashboard.dlq");
    }
}
