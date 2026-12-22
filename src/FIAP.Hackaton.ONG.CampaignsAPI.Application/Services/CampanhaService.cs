using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Mappings;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Entities;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Services;

public sealed class CampanhaService : ICampanhaService
{
    private readonly ICampanhaRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ICampaignsMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CampanhaService> _logger;

    public CampanhaService(
        ICampanhaRepository repository,
        IEventPublisher publisher,
        ICampaignsMetrics metrics,
        TimeProvider timeProvider,
        ILogger<CampanhaService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<CampanhaResponse> CriarAsync(
        CriarCampanhaRequest request,
        string gestorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var campanha = Campanha.Criar(
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.MetaFinanceira,
            request.Status,
            gestorId,
            Agora());

        await _repository.AdicionarAsync(campanha, cancellationToken);
        await PublicarAposPersistirAsync(campanha.ToCriadaEvent(correlationId), RoutingKeys.CampanhaCriada, campanha.Id, cancellationToken);
        _metrics.CampanhaCriada();

        _logger.LogInformation("Campanha {CampanhaId} criada por {GestorId}", campanha.Id, gestorId);

        return campanha.ToResponse();
    }

    public async Task<CampanhaResponse> AtualizarAsync(
        Guid id,
        AtualizarCampanhaRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var campanha = await ObterEntidadeAsync(id, cancellationToken);

        campanha.Atualizar(
            request.Titulo,
            request.Descricao,
            request.DataInicio,
            request.DataFim,
            request.MetaFinanceira,
            request.Status,
            Agora());

        return await PersistirAtualizacaoAsync(campanha, correlationId, cancellationToken);
    }

    public async Task<CampanhaResponse> AlterarStatusAsync(
        Guid id,
        StatusCampanha status,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var campanha = await ObterEntidadeAsync(id, cancellationToken);
        campanha.AlterarStatus(status, Agora());
        return await PersistirAtualizacaoAsync(campanha, correlationId, cancellationToken);
    }

    public async Task<CampanhaResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        (await ObterEntidadeAsync(id, cancellationToken)).ToResponse();

    public async Task<IReadOnlyList<CampanhaResponse>> ListarAsync(StatusCampanha? status, CancellationToken cancellationToken)
    {
        var campanhas = await _repository.ListarAsync(status, cancellationToken);
        return campanhas.Select(c => c.ToResponse()).ToList();
    }

    public async Task<IReadOnlyList<CampanhaTransparenciaResponse>> ListarTransparenciaAsync(CancellationToken cancellationToken)
    {
        var campanhas = await _repository.ListarAsync(StatusCampanha.Ativa, cancellationToken);
        return campanhas
            .Where(c => c.Status == StatusCampanha.Ativa)
            .OrderBy(c => c.DataFim)
            .Select(c => c.ToTransparencia())
            .ToList();
    }

    public async Task<CampanhaTransparenciaResponse> ObterTransparenciaAsync(Guid id, CancellationToken cancellationToken)
    {
        var campanha = await ObterEntidadeAsync(id, cancellationToken);

        if (campanha.Status != StatusCampanha.Ativa)
            throw new NotFoundException("Campanha ativa não encontrada.");

        return campanha.ToTransparencia();
    }

    private async Task<CampanhaResponse> PersistirAtualizacaoAsync(
        Campanha campanha,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        await _repository.AtualizarAsync(campanha, cancellationToken);
        await PublicarAposPersistirAsync(campanha.ToAtualizadaEvent(correlationId), RoutingKeys.CampanhaAtualizada, campanha.Id, cancellationToken);
        _metrics.CampanhaAtualizada(campanha.Status.ToString());

        _logger.LogInformation("Campanha {CampanhaId} atualizada (status {Status})", campanha.Id, campanha.Status);

        return campanha.ToResponse();
    }

    private async Task PublicarAposPersistirAsync(
        IntegrationEvent evento,
        string routingKey,
        Guid campanhaId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _publisher.PublicarAsync(evento, routingKey, cancellationToken);
        }
        catch (EventPublishException ex)
        {
            _logger.LogError(
                ex,
                "Campanha {CampanhaId} gravada, mas o evento {Evento} não foi publicado; os dashboards do BFF ficarão desatualizados até a próxima alteração",
                campanhaId, evento.GetType().Name);
        }
    }

    private async Task<Campanha> ObterEntidadeAsync(Guid id, CancellationToken cancellationToken) =>
        await _repository.ObterPorIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Campanha não encontrada.");

    private DateTime Agora() => _timeProvider.GetUtcNow().UtcDateTime;
}
