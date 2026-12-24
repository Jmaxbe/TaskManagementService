# Task Management Service

Task Management Service on .NET 8 with `Tasks.Api`, an HTTP event listener, and a RabbitMQ event listener. Requirements: [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

## Prerequisites

- Docker Desktop
- .NET 8 SDK (only for `dotnet run` and tests)

## Run with Docker Compose

`.env` is required. Compose reads `Jwt__SigningKey` from `.env` and does not substitute a hidden fallback key.

Windows PowerShell:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

bash:

```bash
cp .env.example .env
docker compose up --build
```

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

Copy `.env.example` to `.env`. Load that file in **each** terminal before `dotnet run`. Connection-string values are quoted so bash does not truncate them at `;`.

Windows PowerShell, in every terminal that will start a host:

```powershell
Copy-Item .env.example .env
Get-Content .env | ForEach-Object {
  if ($_ -match '^\s*#' -or $_ -match '^\s*$') { return }
  $name, $value = $_.Split('=', 2)
  if ($value.StartsWith('"') -and $value.EndsWith('"') -and $value.Length -ge 2) {
    $value = $value.Substring(1, $value.Length - 2)
  }
  Set-Item -Path "Env:$name" -Value $value
}
```

bash, in every terminal that will start a host:

```bash
cp .env.example .env
set -a
source .env
set +a
```

Then start the three hosts in separate terminals, after loading `.env` in that same terminal:

```bash
dotnet run --project src/Tasks.Api
dotnet run --project src/Tasks.Listener.Http
dotnet run --project src/Tasks.Listener.Consumer
```

Local URLs are the same as Compose: `5080`, `5081`, and `5082`. RabbitMQ defaults in appsettings match Compose (`tasks` / `tasks`). `Jwt__SigningKey` must be present in the process environment.

## Scenario

`POST /api/v1/projects` returns the project id and name. It does not return `typeId`. After creating a project, call `GET /api/v1/projects/{id}/types` and use the default `Task` type id.

Invitation mail points at Swagger: [http://localhost:5080/swagger](http://localhost:5080/swagger). Login itself is `POST /api/v1/auth/login`.

### Windows PowerShell

PowerShell strips JSON double quotes from `curl.exe` arguments. Use `Invoke-RestMethod`.

1. Log in as the seed admin:

```powershell
$admin = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/auth/login -ContentType 'application/json' -Body '{"email":"admin@example.local","password":"Admin1234"}'
$adminToken = $admin.accessToken
```

2. Create a user with the admin access token. The temporary password is in Mailpit at [http://localhost:8025](http://localhost:8025):

```powershell
$created = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/admin/users -Headers @{ Authorization = "Bearer $adminToken" } -ContentType 'application/json' -Body '{"email":"user@example.local","lastName":"User","firstName":"Ada"}'
```

3. Log in as that user, then change the password:

```powershell
$userLogin = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/auth/login -ContentType 'application/json' -Body '{"email":"user@example.local","password":"<temporary-password>"}'
$userToken = $userLogin.accessToken
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/auth/change-password -Headers @{ Authorization = "Bearer $userToken" } -ContentType 'application/json' -Body '{"currentPassword":"<temporary-password>","newPassword":"User1234"}'
$userLogin = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/auth/login -ContentType 'application/json' -Body '{"email":"user@example.local","password":"User1234"}'
$userToken = $userLogin.accessToken
```

4. Allow project creation, then create a project, read the default type, create a task, and add a comment. Use the user id from `GET /api/v1/auth/me`:

```powershell
$me = Invoke-RestMethod -Method Get -Uri http://localhost:5080/api/v1/auth/me -Headers @{ Authorization = "Bearer $userToken" }
Invoke-RestMethod -Method Patch -Uri "http://localhost:5080/api/v1/admin/users/$($me.id)" -Headers @{ Authorization = "Bearer $adminToken" } -ContentType 'application/json' -Body '{"canCreateProjects":true}'
$userLogin = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/auth/login -ContentType 'application/json' -Body '{"email":"user@example.local","password":"User1234"}'
$userToken = $userLogin.accessToken
$project = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/projects -Headers @{ Authorization = "Bearer $userToken" } -ContentType 'application/json' -Body '{"name":"Demo"}'
$types = Invoke-RestMethod -Method Get -Uri "http://localhost:5080/api/v1/projects/$($project.id)/types" -Headers @{ Authorization = "Bearer $userToken" }
$typeId = $types[0].id
$task = Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/tasks -Headers @{ Authorization = "Bearer $userToken"; 'Idempotency-Key' = 'demo-1' } -ContentType 'application/json' -Body "{`"projectId`":`"$($project.id)`",`"typeId`":`"$typeId`",`"title`":`"First task`",`"description`":`"Created from README`"}"
Invoke-RestMethod -Method Post -Uri "http://localhost:5080/api/v1/tasks/$($task.id)/comments" -Headers @{ Authorization = "Bearer $userToken" } -ContentType 'application/json' -Body '{"body":"Hello"}'
```

5. Read delivered events with the user token:

```powershell
Invoke-RestMethod -Method Get -Uri http://localhost:5081/api/v1/events -Headers @{ Authorization = "Bearer $userToken" }
Invoke-RestMethod -Method Get -Uri http://localhost:5082/api/v1/events -Headers @{ Authorization = "Bearer $userToken" }
```

### bash

```bash
curl -s -X POST http://localhost:5080/api/v1/auth/login -H "Content-Type: application/json" -d '{"email":"admin@example.local","password":"Admin1234"}'
```

Create a user with the admin access token. The temporary password is in Mailpit at [http://localhost:8025](http://localhost:8025):

```bash
curl -s -X POST http://localhost:5080/api/v1/admin/users -H "Authorization: Bearer <admin-access-token>" -H "Content-Type: application/json" -d '{"email":"user@example.local","lastName":"User","firstName":"Ada"}'
```

Log in as that user, then change the password:

```bash
curl -s -X POST http://localhost:5080/api/v1/auth/login -H "Content-Type: application/json" -d '{"email":"user@example.local","password":"<temporary-password>"}'
curl -s -X POST http://localhost:5080/api/v1/auth/change-password -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"currentPassword":"<temporary-password>","newPassword":"User1234"}'
```

Allow project creation, then create a project, read the default type, create a task, and add a comment:

```bash
curl -s http://localhost:5080/api/v1/auth/me -H "Authorization: Bearer <user-access-token>"
curl -s -X PATCH http://localhost:5080/api/v1/admin/users/<user-id> -H "Authorization: Bearer <admin-access-token>" -H "Content-Type: application/json" -d '{"canCreateProjects":true}'
curl -s -X POST http://localhost:5080/api/v1/projects -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"name":"Demo"}'
curl -s http://localhost:5080/api/v1/projects/<project-id>/types -H "Authorization: Bearer <user-access-token>"
curl -s -X POST http://localhost:5080/api/v1/tasks -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -H "Idempotency-Key: demo-1" -d '{"projectId":"<project-id>","typeId":"<type-id>","title":"First task","description":"Created from README"}'
curl -s -X POST http://localhost:5080/api/v1/tasks/<task-id>/comments -H "Authorization: Bearer <user-access-token>" -H "Content-Type: application/json" -d '{"body":"Hello"}'
```

Read delivered events with the user token:

```bash
curl -s http://localhost:5081/api/v1/events -H "Authorization: Bearer <user-access-token>"
curl -s http://localhost:5082/api/v1/events -H "Authorization: Bearer <user-access-token>"
```

Avatar uploads default to local disk. To store avatars in MinIO, set `AvatarStorage__Provider=S3` in `.env` and restart `tasks-api`. Compose already points S3 settings at MinIO.

## Build and test

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```
