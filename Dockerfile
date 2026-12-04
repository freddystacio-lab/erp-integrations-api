# ---------------------------------------------------------------
# Etapa 1: restauracion y compilacion
# ---------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Se copian primero los archivos de proyecto para que la restauracion de
# NuGet aproveche la cache de Docker cuando solo cambian los archivos .cs.
COPY src/ErpIntegrations.Domain/ErpIntegrations.Domain.csproj         src/ErpIntegrations.Domain/
COPY src/ErpIntegrations.Application/ErpIntegrations.Application.csproj src/ErpIntegrations.Application/
COPY src/ErpIntegrations.Infrastructure/ErpIntegrations.Infrastructure.csproj src/ErpIntegrations.Infrastructure/
COPY src/ErpIntegrations.Api/ErpIntegrations.Api.csproj                 src/ErpIntegrations.Api/
RUN dotnet restore src/ErpIntegrations.Api/ErpIntegrations.Api.csproj

COPY . .
RUN dotnet publish src/ErpIntegrations.Api/ErpIntegrations.Api.csproj \
    --configuration Release \
    --output /app/publish \
    /p:UseAppHost=false

# ---------------------------------------------------------------
# Etapa 2: ejecucion
# ---------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# La imagen de .NET 8 trae un usuario sin privilegios (APP_UID).
USER $APP_UID

ENTRYPOINT ["dotnet", "ErpIntegrations.Api.dll"]
