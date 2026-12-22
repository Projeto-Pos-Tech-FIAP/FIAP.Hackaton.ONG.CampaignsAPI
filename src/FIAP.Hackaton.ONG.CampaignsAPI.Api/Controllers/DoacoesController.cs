using FIAP.Hackaton.ONG.CampaignsAPI.Api.Security;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Api.Controllers;

[ApiController]
[Route("api/doacoes")]
[Authorize(Roles = Roles.Doador)]
[Produces("application/json")]
[SwaggerTag("Processo de doação — exclusivo para doadores logados")]
public sealed class DoacoesController : ControllerBase
{
    private readonly IDoacaoService _service;

    public DoacoesController(IDoacaoService service)
    {
        _service = service;
    }

    [HttpPost]
    [SwaggerOperation(
        Summary = "Envia uma intenção de doação",
        Description = "Valida a campanha (não aceita encerradas ou canceladas) e publica DoacaoRecebidaEvent no RabbitMQ. A API não altera o valor arrecadado: o DonationWorker consome a fila e o atualiza. Responde 202 Accepted.")]
    [ProducesResponseType<DoacaoRecebidaResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DoacaoRecebidaResponse>> RegistrarIntencao([FromBody] CriarDoacaoRequest request, CancellationToken cancellationToken)
    {
        var resposta = await _service.RegistrarIntencaoAsync(request, User.ObterUsuario(), HttpContext.ObterCorrelationId(), cancellationToken);
        return Accepted(resposta);
    }
}
