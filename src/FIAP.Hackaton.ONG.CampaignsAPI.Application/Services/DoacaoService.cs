using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Events;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Exceptions;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.Services;

public sealed class DoacaoService : IDoacaoService
{
    public const decimal ValorMaximoDoacao = 1_000_000m;

    private readonly ICampanhaRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ICampaignsMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DoacaoService> _logger;

    public DoacaoService(
        ICampanhaRepository repository,
        IEventPublisher publisher,
        ICampaignsMetrics metrics,
        TimeProvider timeProvider,
        ILogger<DoacaoService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DoacaoRecebidaResponse> RegistrarIntencaoAsync(
        CriarDoacaoRequest request,
        UsuarioAutenticado doador,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        ValidarValor(request.ValorDoacao);

        var campanha = await _repository.ObterPorIdAsync(request.IdCampanha, cancellationToken)
            ?? throw new NotFoundException("Campanha não encontrada.");

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var motivoRecusa = campanha.MotivoRecusaDoacao(agora);

        if (motivoRecusa is not null)
        {
            _metrics.DoacaoRecusada(campanha.Status.ToString());
            _logger.LogWarning(
                "Doação recusada para a campanha {CampanhaId} ({Status}): {Motivo}",
                campanha.Id, campanha.Status, motivoRecusa);
            throw new DomainException(motivoRecusa);
        }

        var evento = new DoacaoRecebidaEvent
        {
            DoacaoId = Guid.NewGuid(),
            CampanhaId = campanha.Id,
            CampanhaTitulo = campanha.Titulo,
            DoadorId = doador.Id,
            DoadorNome = doador.Nome,
            DoadorEmail = doador.Email,
            Valor = request.ValorDoacao,
            RecebidaEm = agora,
            CorrelationId = correlationId
        };

        await _publisher.PublicarAsync(evento, RoutingKeys.DoacaoRecebida, cancellationToken);
        _metrics.DoacaoRecebida(evento.Valor);

        _logger.LogInformation(
            "Intenção de doação {DoacaoId} de {Valor} para a campanha {CampanhaId} publicada pelo doador {DoadorId}",
            evento.DoacaoId, evento.Valor, evento.CampanhaId, evento.DoadorId);

        return new DoacaoRecebidaResponse(
            evento.DoacaoId,
            evento.CampanhaId,
            evento.Valor,
            "Recebida",
            evento.RecebidaEm,
            "Doação recebida e enviada para processamento. O valor arrecadado da campanha será atualizado em instantes.");
    }

    private static void ValidarValor(decimal valor)
    {
        if (valor <= 0)
            throw new DomainException("O valor da doação deve ser maior que zero.");

        if (valor > ValorMaximoDoacao)
            throw new DomainException($"O valor da doação não pode ultrapassar {ValorMaximoDoacao:N2}.");

        if (decimal.Round(valor, 2) != valor)
            throw new DomainException("O valor da doação deve ter no máximo duas casas decimais.");
    }
}
