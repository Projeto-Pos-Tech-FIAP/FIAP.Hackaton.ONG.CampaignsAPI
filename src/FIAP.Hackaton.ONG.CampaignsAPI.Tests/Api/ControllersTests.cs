using System.Reflection;
using System.Security.Claims;
using FIAP.Hackaton.ONG.CampaignsAPI.Api.Controllers;
using FIAP.Hackaton.ONG.CampaignsAPI.Api.Security;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.DTOs;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Tests.Api;

public class ControllersTests
{
    private static ControllerContext ContextoComUsuario(string sub, string role)
    {
        var identidade = new ClaimsIdentity(
        [
            new Claim("sub", sub),
            new Claim("name", "Maria Souza"),
            new Claim("email", "maria@email.com"),
            new Claim(KeycloakAuthentication.RolesClaim, role)
        ], "Bearer", "preferred_username", KeycloakAuthentication.RolesClaim);

        var http = new DefaultHttpContext { User = new ClaimsPrincipal(identidade) };
        http.Request.Headers[HttpContextExtensions.CorrelationHeader] = "corr-controller";
        return new ControllerContext { HttpContext = http };
    }

    [Fact]
    public async Task DoacoesController_Post_DeveResponder202ComUsuarioDoToken()
    {
        var service = new Mock<IDoacaoService>();
        var resposta = new DoacaoRecebidaResponse(Guid.NewGuid(), Guid.NewGuid(), 80m, "Recebida", DateTime.UtcNow, "ok");
        service
            .Setup(s => s.RegistrarIntencaoAsync(It.IsAny<CriarDoacaoRequest>(), It.IsAny<UsuarioAutenticado>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resposta);

        var controller = new DoacoesController(service.Object) { ControllerContext = ContextoComUsuario("doador-7", Roles.Doador) };

        var resultado = await controller.RegistrarIntencao(new CriarDoacaoRequest { IdCampanha = resposta.IdCampanha, ValorDoacao = 80m }, CancellationToken.None);

        resultado.Result.Should().BeOfType<AcceptedResult>().Which.Value.Should().Be(resposta);
        service.Verify(s => s.RegistrarIntencaoAsync(
            It.IsAny<CriarDoacaoRequest>(),
            It.Is<UsuarioAutenticado>(u => u.Id == "doador-7" && u.Nome == "Maria Souza" && u.Email == "maria@email.com"),
            "corr-controller",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CampanhasController_Post_DeveResponder201ComLocation()
    {
        var service = new Mock<ICampanhaService>();
        var criada = new CampanhaResponse(Guid.NewGuid(), "T", "D", DateTime.UtcNow, DateTime.UtcNow.AddDays(1), 100m, StatusCampanha.Ativa, 0, 0, 0, DateTime.UtcNow, DateTime.UtcNow);
        service
            .Setup(s => s.CriarAsync(It.IsAny<CriarCampanhaRequest>(), "gestor-1", It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(criada);

        var controller = new CampanhasController(service.Object) { ControllerContext = ContextoComUsuario("gestor-1", Roles.GestorOng) };

        var resultado = await controller.Criar(new CriarCampanhaRequest(), CancellationToken.None);

        var created = resultado.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(CampanhasController.ObterPorId));
        created.RouteValues!["id"].Should().Be(criada.Id);
    }

    [Theory]
    [InlineData(typeof(CampanhasController), Roles.GestorOng)]
    [InlineData(typeof(DoacoesController), Roles.Doador)]
    public void Controllers_Protegidos_DevemExigirARoleCorreta(Type controller, string role)
    {
        var atributo = controller.GetCustomAttribute<AuthorizeAttribute>();

        atributo.Should().NotBeNull();
        atributo!.Roles.Should().Be(role);
    }

    [Fact]
    public void TransparenciaController_DeveSerPublico()
    {
        typeof(TransparenciaController).GetCustomAttribute<AllowAnonymousAttribute>().Should().NotBeNull();
        typeof(TransparenciaController).GetCustomAttribute<AuthorizeAttribute>().Should().BeNull();
    }
}
