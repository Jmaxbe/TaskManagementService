FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/BuildingBlocks.Contracts/BuildingBlocks.Contracts.csproj src/BuildingBlocks.Contracts/
COPY src/Tasks.Listener.Consumer.Domain/Tasks.Listener.Consumer.Domain.csproj src/Tasks.Listener.Consumer.Domain/
COPY src/Tasks.Listener.Consumer.Application/Tasks.Listener.Consumer.Application.csproj src/Tasks.Listener.Consumer.Application/
COPY src/Tasks.Listener.Consumer.Infrastructure/Tasks.Listener.Consumer.Infrastructure.csproj src/Tasks.Listener.Consumer.Infrastructure/
COPY src/Tasks.Listener.Consumer/Tasks.Listener.Consumer.csproj src/Tasks.Listener.Consumer/

RUN dotnet restore src/Tasks.Listener.Consumer/Tasks.Listener.Consumer.csproj

COPY src/BuildingBlocks.Contracts/ src/BuildingBlocks.Contracts/
COPY src/Tasks.Listener.Consumer.Domain/ src/Tasks.Listener.Consumer.Domain/
COPY src/Tasks.Listener.Consumer.Application/ src/Tasks.Listener.Consumer.Application/
COPY src/Tasks.Listener.Consumer.Infrastructure/ src/Tasks.Listener.Consumer.Infrastructure/
COPY src/Tasks.Listener.Consumer/ src/Tasks.Listener.Consumer/

RUN dotnet publish src/Tasks.Listener.Consumer/Tasks.Listener.Consumer.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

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
ENTRYPOINT ["dotnet", "Tasks.Listener.Consumer.dll"]
