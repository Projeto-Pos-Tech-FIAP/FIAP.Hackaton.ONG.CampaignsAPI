using System.Text.Json.Serialization;
using FIAP.Hackaton.ONG.CampaignsAPI.Api.Configurations;
using FIAP.Hackaton.ONG.CampaignsAPI.Api.Handlers;
using FIAP.Hackaton.ONG.CampaignsAPI.Api.Security;
using FIAP.Hackaton.ONG.CampaignsAPI.Application.Extensions;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Extensions;
using Prometheus;

const string Servico = "campaigns-api";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSwaggerDocumentation(
    "Conexão Solidária — CampaignsAPI",
    "Gestão de campanhas (GestorONG), painel de transparência (público) e intenção de doação (Doador), que publica DoacaoRecebidaEvent no RabbitMQ.");

builder.Services.AddKeycloakAuthentication(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddInfrastructureChecks().ForwardToPrometheus();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpMetrics();
app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthEndpoints(Servico);
app.MapMetrics();

app.Run();

public partial class Program;
