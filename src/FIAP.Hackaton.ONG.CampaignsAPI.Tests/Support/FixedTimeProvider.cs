namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Support;

public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _agora;

    public FixedTimeProvider(DateTime agoraUtc)
    {
        _agora = new DateTimeOffset(DateTime.SpecifyKind(agoraUtc, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _agora;
}
