FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/BuildingBlocks.Contracts/BuildingBlocks.Contracts.csproj src/BuildingBlocks.Contracts/
COPY src/Tasks.Api.Domain/Tasks.Api.Domain.csproj src/Tasks.Api.Domain/
COPY src/Tasks.Api.Application/Tasks.Api.Application.csproj src/Tasks.Api.Application/
COPY src/Tasks.Api.Infrastructure/Tasks.Api.Infrastructure.csproj src/Tasks.Api.Infrastructure/
COPY src/Tasks.Api/Tasks.Api.csproj src/Tasks.Api/

RUN dotnet restore src/Tasks.Api/Tasks.Api.csproj

COPY src/BuildingBlocks.Contracts/ src/BuildingBlocks.Contracts/
COPY src/Tasks.Api.Domain/ src/Tasks.Api.Domain/
COPY src/Tasks.Api.Application/ src/Tasks.Api.Application/
COPY src/Tasks.Api.Infrastructure/ src/Tasks.Api.Infrastructure/
COPY src/Tasks.Api/ src/Tasks.Api/

RUN dotnet publish src/Tasks.Api/Tasks.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/logs /app/data/avatars \
    && chown -R app:app /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build --chown=app:app /app/publish .
ENTRYPOINT ["/bin/sh", "-c", "mkdir -p /app/logs /app/data/avatars && chown -R app:app /app/logs /app/data && exec setpriv --reuid=1654 --regid=1654 --init-groups --inh-caps=-all -- dotnet Tasks.Api.dll"]
