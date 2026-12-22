namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;

public sealed record DoacaoRecebidaEvent : IntegrationEvent
{
    public required Guid DoacaoId { get; init; }
    public required Guid CampanhaId { get; init; }
    public required string CampanhaTitulo { get; init; }
    public required string DoadorId { get; init; }
    public required string DoadorNome { get; init; }
    public required string DoadorEmail { get; init; }
    public required decimal Valor { get; init; }
    public required DateTime RecebidaEm { get; init; }
}
