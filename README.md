# Task Management Service

Task Management Service on .NET 8. Full requirements: [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

## Run with Docker Compose

```bash
docker compose up --build
```

## Run locally

```bash
dotnet restore
dotnet test
dotnet run --project src/Tasks.Api
```

Setup details will be completed as services land.
