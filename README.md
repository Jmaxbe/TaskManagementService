# Task Management Service

Task Management Service on .NET 8 with `Tasks.Api`, an HTTP event listener, and a RabbitMQ event listener. Requirements: [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

## Prerequisites

- Docker Desktop
- .NET 8 SDK (only for `dotnet run` and tests)

## Run with Docker Compose

```bash
copy .env.example .env
docker compose up --build
```

On Linux or macOS use `cp .env.example .env`.

Compose starts PostgreSQL, RabbitMQ, Mailpit, MinIO, `tasks-api`, `listener-http`, and `listener-consumer`. Each app applies EF Core migrations on startup. `Tasks.Api` seeds `SystemAdmin` from `SystemAdmin__*` in `.env`.

Default URLs:

- Tasks.Api: [http://localhost:5080/swagger](http://localhost:5080/swagger) and [http://localhost:5080/health](http://localhost:5080/health)
- Tasks.Listener.Http: [http://localhost:5081/swagger](http://localhost:5081/swagger) and [http://localhost:5081/health](http://localhost:5081/health)
- Tasks.Listener.Consumer: [http://localhost:5082/swagger](http://localhost:5082/swagger) and [http://localhost:5082/health](http://localhost:5082/health)
- Mailpit: [http://localhost:8025](http://localhost:8025)
- MinIO console: [http://localhost:9001](http://localhost:9001)
- RabbitMQ management: [http://localhost:15672](http://localhost:15672)

Seed admin login from `.env.example`: `admin@example.local` / `Admin1234`.

Stop the stack:

```bash
docker compose down
```

## Run locally with `dotnet run`

Start infrastructure only:

```bash
docker compose up -d postgres rabbitmq mailpit minio
```

Copy `.env.example` to `.env`, then load it into the current shell.

Windows PowerShell:

```powershell
Copy-Item .env.example .env
Get-Content .env | ForEach-Object {
  if ($_ -match '^\s*#' -or $_ -match '^\s*$') { return }
  $name, $value = $_.Split('=', 2)
  Set-Item -Path "Env:$name" -Value $value
}
```

bash:

```bash
cp .env.example .env
set -a
source .env
set +a
```

Then start the three hosts in separate terminals:

```bash
dotnet run --project src/Tasks.Api
dotnet run --project src/Tasks.Listener.Http
dotnet run --project src/Tasks.Listener.Consumer
```

Local URLs are the same as Compose: `5080`, `5081`, and `5082`.

## Scenario

The samples below use `curl.exe` so they work in both bash and Windows PowerShell. JSON bodies use single quotes.

1. Log in as the seed admin:

```bash
curl.exe -s -X POST http://localhost:5080/api/v1/auth/login -H "Content-Type: application/json" -d '{"email":"admin@example.local","password":"Admin1234"}'
```

2. Create a user with the admin access token. The temporary password is in Mailpit at [http://localhost:8025](http://localhost:8025):

```bash
curl.exe -s -X POST http://localhost:5080/api/v1/admin/users -H "Authorization: Bearer <admin-access-token>" -H "Content-Type: application/json" -d '{"email":"user@example.local","lastName":"User","firstName":"Ada"}'
```

3. Log in as that user, then change the password:

```bash
curl.exe -s -X POST http://localhost:5080/api/v1/auth/login -H "Content-Type: application/json" -d '{"email":"user@example.local","password":"<temporary-password>"}'
curl.exe -s -X POST http://localhost:5080/api/v1/auth/change-password -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"currentPassword":"<temporary-password>","newPassword":"User1234"}'
```

4. Allow project creation, then create a project, a task, and a comment. Use the user id from `GET /api/v1/auth/me` and the project/type ids from the create responses:

```bash
curl.exe -s -X PATCH http://localhost:5080/api/v1/admin/users/<user-id> -H "Authorization: Bearer <admin-access-token>" -H "Content-Type: application/json" -d '{"canCreateProjects":true}'
curl.exe -s -X POST http://localhost:5080/api/v1/projects -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"name":"Demo"}'
curl.exe -s -X POST http://localhost:5080/api/v1/tasks -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -H "Idempotency-Key: demo-1" -d '{"projectId":"<project-id>","typeId":"<type-id>","title":"First task","description":"Created from README"}'
curl.exe -s -X POST http://localhost:5080/api/v1/tasks/<task-id>/comments -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"body":"Hello"}'
```

5. Read delivered events with the user token:

```bash
curl.exe -s http://localhost:5081/api/v1/events -H "Authorization: Bearer <user-access-token>"
curl.exe -s http://localhost:5082/api/v1/events -H "Authorization: Bearer <user-access-token>"
```

Avatar uploads default to local disk. To store avatars in MinIO, set `AvatarStorage__Provider=S3` in `.env` and restart `tasks-api`. Compose already points S3 settings at MinIO.

## Build and test

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```
