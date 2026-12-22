FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/FIAP.Hackaton.ONG.CampaignsAPI.Domain/FIAP.Hackaton.ONG.CampaignsAPI.Domain.csproj src/FIAP.Hackaton.ONG.CampaignsAPI.Domain/
COPY src/FIAP.Hackaton.ONG.CampaignsAPI.Application/FIAP.Hackaton.ONG.CampaignsAPI.Application.csproj src/FIAP.Hackaton.ONG.CampaignsAPI.Application/
COPY src/FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure/FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure.csproj src/FIAP.Hackaton.ONG.CampaignsAPI.Infrastructure/
COPY src/FIAP.Hackaton.ONG.CampaignsAPI.Api/FIAP.Hackaton.ONG.CampaignsAPI.Api.csproj src/FIAP.Hackaton.ONG.CampaignsAPI.Api/
RUN dotnet restore src/FIAP.Hackaton.ONG.CampaignsAPI.Api/FIAP.Hackaton.ONG.CampaignsAPI.Api.csproj

COPY src/ src/
RUN dotnet publish src/FIAP.Hackaton.ONG.CampaignsAPI.Api/FIAP.Hackaton.ONG.CampaignsAPI.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
ENTRYPOINT ["dotnet", "FIAP.Hackaton.ONG.CampaignsAPI.Api.dll"]
