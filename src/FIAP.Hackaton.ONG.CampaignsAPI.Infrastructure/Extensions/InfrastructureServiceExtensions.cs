using FIAP.Hackaton.ONG.CampaignsAPI.Application.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Domain.Interfaces;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Observability;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Outbox;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence;
using FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        MongoConfiguration.Registrar();

        services.Configure<MongoDbSettings>(configuration.GetSection(MongoDbSettings.SectionName));
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            clientSettings.ApplicationName = "campaigns-api";
            return new MongoClient(clientSettings);
        });
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<ICampanhaRepository, CampanhaRepository>();
        services.AddHostedService<MongoIndexesInitializer>();

        services.AddRabbitMqMessaging(configuration);
        services.AddSingleton<OutboxSinal>();
        services.AddHostedService<OutboxRelay>();
        services.AddSingleton<ICampaignsMetrics, CampaignsMetrics>();

        return services;
    }

    public static IHealthChecksBuilder AddInfrastructureChecks(this IHealthChecksBuilder builder) =>
        builder
            .AddCheck<MongoHealthCheck>("mongodb", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5));
}
