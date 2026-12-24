FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/BuildingBlocks.Contracts/BuildingBlocks.Contracts.csproj src/BuildingBlocks.Contracts/
COPY src/Tasks.Listener.Http.Domain/Tasks.Listener.Http.Domain.csproj src/Tasks.Listener.Http.Domain/
COPY src/Tasks.Listener.Http.Application/Tasks.Listener.Http.Application.csproj src/Tasks.Listener.Http.Application/
COPY src/Tasks.Listener.Http.Infrastructure/Tasks.Listener.Http.Infrastructure.csproj src/Tasks.Listener.Http.Infrastructure/
COPY src/Tasks.Listener.Http/Tasks.Listener.Http.csproj src/Tasks.Listener.Http/

RUN dotnet restore src/Tasks.Listener.Http/Tasks.Listener.Http.csproj

COPY src/BuildingBlocks.Contracts/ src/BuildingBlocks.Contracts/
COPY src/Tasks.Listener.Http.Domain/ src/Tasks.Listener.Http.Domain/
COPY src/Tasks.Listener.Http.Application/ src/Tasks.Listener.Http.Application/
COPY src/Tasks.Listener.Http.Infrastructure/ src/Tasks.Listener.Http.Infrastructure/
COPY src/Tasks.Listener.Http/ src/Tasks.Listener.Http/

RUN dotnet publish src/Tasks.Listener.Http/Tasks.Listener.Http.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/logs \
    && chown -R app:app /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build --chown=app:app /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Tasks.Listener.Http.dll"]
