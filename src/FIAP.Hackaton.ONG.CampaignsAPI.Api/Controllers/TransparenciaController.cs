using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Api.Controllers;

[ApiController]
[Route("api/transparencia/campanhas")]
[AllowAnonymous]
[Produces("application/json")]
[SwaggerTag("Painel de transparência — público")]
public sealed class TransparenciaController : ControllerBase
{
    private readonly ICampanhaService _service;

    public TransparenciaController(ICampanhaService service)
    {
        _service = service;
    }

    [HttpGet]
    [SwaggerOperation(
        Summary = "Lista as campanhas ativas",
        Description = "Retorna apenas campanhas com status Ativa, com título, meta financeira e o valor total arrecadado com base nas doações já processadas pelo DonationWorker.")]
    [ProducesResponseType<IReadOnlyList<CampanhaTransparenciaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CampanhaTransparenciaResponse>>> ListarAtivas(CancellationToken cancellationToken) =>
        Ok(await _service.ListarTransparenciaAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Detalha uma campanha ativa")]
    [ProducesResponseType<CampanhaTransparenciaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampanhaTransparenciaResponse>> ObterAtiva(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.ObterTransparenciaAsync(id, cancellationToken));
}
