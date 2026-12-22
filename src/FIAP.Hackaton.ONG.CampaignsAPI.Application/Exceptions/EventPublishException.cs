namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Exceptions;

public sealed class EventPublishException : Exception
{
    public EventPublishException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
