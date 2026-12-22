using FIAP.Hackaton.ONG.CampaignsAPI.Api.Security;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Api.Controllers;

[ApiController]
[Route("api/campanhas")]
[Authorize(Roles = Roles.GestorOng)]
[Produces("application/json")]
[SwaggerTag("Gestão de campanhas — exclusivo para a role GestorONG")]
public sealed class CampanhasController : ControllerBase
{
    private readonly ICampanhaService _service;

    public CampanhasController(ICampanhaService service)
    {
        _service = service;
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Cria uma campanha de arrecadação",
        Description = "A data de término não pode estar no passado e a meta financeira deve ser maior que zero. Publica CampanhaCriadaEvent no RabbitMQ.")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CampanhaResponse>> Criar([FromBody] CriarCampanhaRequest request, CancellationToken cancellationToken)
    {
        var campanha = await _service.CriarAsync(request, User.ObterUsuario().Id, HttpContext.ObterCorrelationId(), cancellationToken);
        return CreatedAtAction(nameof(ObterPorId), new { id = campanha.Id }, campanha);
    }

    [HttpPut("{id:guid}")]
    [SwaggerOperation(
        Summary = "Edita uma campanha",
        Description = "Altera todos os dados editáveis, inclusive o status. O valor arrecadado nunca é alterado por este endpoint — só o DonationWorker o atualiza.")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampanhaResponse>> Atualizar(Guid id, [FromBody] AtualizarCampanhaRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.AtualizarAsync(id, request, HttpContext.ObterCorrelationId(), cancellationToken));

    [HttpPatch("{id:guid}/status")]
    [SwaggerOperation(Summary = "Altera o status de uma campanha", Description = "Ativa, Concluida ou Cancelada.")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampanhaResponse>> AlterarStatus(Guid id, [FromBody] AlterarStatusCampanhaRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.AlterarStatusAsync(id, request.Status, HttpContext.ObterCorrelationId(), cancellationToken));

    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Detalha uma campanha")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampanhaResponse>> ObterPorId(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.ObterPorIdAsync(id, cancellationToken));

    [HttpGet]
    [SwaggerOperation(Summary = "Lista campanhas de qualquer status", Description = "Filtro opcional por status.")]
    [ProducesResponseType<IReadOnlyList<CampanhaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CampanhaResponse>>> Listar([FromQuery] StatusCampanha? status, CancellationToken cancellationToken) =>
        Ok(await _service.ListarAsync(status, cancellationToken));
}
