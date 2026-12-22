namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Messaging;

public sealed record MensagemSaida(Guid MessageId, string Tipo, string RoutingKey, string? CorrelationId, ReadOnlyMemory<byte> Corpo);

public interface IMensagemPublisher
{
    Task PublicarBrutoAsync(MensagemSaida mensagem, CancellationToken cancellationToken);
}
