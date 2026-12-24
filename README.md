# Task Management Service

Task Management Service on .NET 8. Full requirements: [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

This repository currently contains the solution foundation: shared event contracts, Clean Architecture projects for the API and both listeners, health endpoints, and tests.

## Prerequisites

- .NET 8 SDK
- Docker Desktop (for local infrastructure)

## Start infrastructure

PostgreSQL, RabbitMQ, Mailpit, and MinIO:

```bash
docker compose up -d
```

Local endpoints:

- PostgreSQL: `localhost:5432` (user `postgres`, password `postgres`)
- PostgreSQL databases: `tasks`, `listener_http`, `listener_consumer`
- RabbitMQ management: [http://localhost:15672](http://localhost:15672)
- Mailpit: [http://localhost:8025](http://localhost:8025)
- MinIO API: `localhost:9000`, console: [http://localhost:9001](http://localhost:9001)

Application containers are not part of this slice. Run the hosts with `dotnet run`.

## Restore, build, and test

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```

Unit tests only:

```bash
dotnet test --configuration Release --filter "Category!=Integration"
```

Integration tests only:

```bash
dotnet test --configuration Release --filter "Category=Integration"
```

## Run locally

```bash
dotnet run --project src/Tasks.Api
dotnet run --project src/Tasks.Listener.Http
dotnet run --project src/Tasks.Listener.Consumer
```

Development URLs:

- Tasks.Api: [http://localhost:5080/swagger](http://localhost:5080/swagger) and [http://localhost:5080/health](http://localhost:5080/health)
- Tasks.Listener.Http: [http://localhost:5081/swagger](http://localhost:5081/swagger) and [http://localhost:5081/health](http://localhost:5081/health)
- Tasks.Listener.Consumer: [http://localhost:5082/swagger](http://localhost:5082/swagger) and [http://localhost:5082/health](http://localhost:5082/health)

Auth, tasks, persistence, and event delivery are not implemented yet.
