namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
