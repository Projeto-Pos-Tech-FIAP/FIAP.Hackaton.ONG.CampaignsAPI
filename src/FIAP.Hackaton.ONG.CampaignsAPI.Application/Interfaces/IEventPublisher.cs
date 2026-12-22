using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;

public interface IEventPublisher
{
    Task PublicarAsync(IntegrationEvent evento, string routingKey, CancellationToken cancellationToken);
}
