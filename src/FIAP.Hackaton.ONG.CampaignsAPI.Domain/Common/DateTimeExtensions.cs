namespace FIAP.Hackaton.ONG.CampaignsAPI.Domain.Common;

public static class DateTimeExtensions
{
    public static DateTime ParaUtc(this DateTime valor) => valor.Kind switch
    {
        DateTimeKind.Utc => valor,
        DateTimeKind.Local => valor.ToUniversalTime(),
        _ => DateTime.SpecifyKind(valor, DateTimeKind.Utc)
    };
}
