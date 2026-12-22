using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Support;

public sealed class CampanhaBuilder
{
    public static readonly DateTime Agora = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private Guid _id = Guid.NewGuid();
    private string _titulo = "Natal Solidário";
    private DateTime _inicio = Agora.AddDays(-10);
    private DateTime _fim = Agora.AddDays(20);
    private decimal _meta = 10_000m;
    private decimal _arrecadado;
    private StatusCampanha _status = StatusCampanha.Ativa;

    public static CampanhaBuilder Nova() => new();

    public CampanhaBuilder ComId(Guid id) { _id = id; return this; }
    public CampanhaBuilder ComTitulo(string titulo) { _titulo = titulo; return this; }
    public CampanhaBuilder ComPeriodo(DateTime inicio, DateTime fim) { _inicio = inicio; _fim = fim; return this; }
    public CampanhaBuilder ComMeta(decimal meta) { _meta = meta; return this; }
    public CampanhaBuilder ComArrecadado(decimal valor) { _arrecadado = valor; return this; }
    public CampanhaBuilder ComStatus(StatusCampanha status) { _status = status; return this; }

    public Campanha Build() => Campanha.Restaurar(
        _id,
        _titulo,
        "Arrecadação de brinquedos e cestas para as crianças acolhidas.",
        _inicio,
        _fim,
        _meta,
        _status,
        _arrecadado,
        0,
        "gestor-1",
        Agora.AddDays(-15),
        Agora.AddDays(-15));
}
