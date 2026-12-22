using System.ComponentModel.DataAnnotations;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;

public sealed record CriarDoacaoRequest
{
    [Required(ErrorMessage = "O IdCampanha é obrigatório.")]
    public Guid IdCampanha { get; init; }

    [Required(ErrorMessage = "O ValorDoacao é obrigatório.")]
    public decimal ValorDoacao { get; init; }
}

public sealed record DoacaoRecebidaResponse(
    Guid IdDoacao,
    Guid IdCampanha,
    decimal ValorDoacao,
    string Status,
    DateTime RecebidaEm,
    string Mensagem);

public sealed record UsuarioAutenticado(string Id, string Nome, string Email);
