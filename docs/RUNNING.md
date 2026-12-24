# Running locally

## Infrastructure

```bash
docker compose up -d postgres rabbitmq mailpit minio
```

Copy `.env.example` to `.env` and load it in each host terminal. Connection strings are quoted for bash.

PowerShell:

```powershell
Get-Content .env | ForEach-Object {
  if ($_ -match '^\s*#' -or $_ -match '^\s*$') { return }
  $name, $value = $_.Split('=', 2)
  if ($value.StartsWith('"') -and $value.EndsWith('"') -and $value.Length -ge 2) {
    $value = $value.Substring(1, $value.Length - 2)
  }
  Set-Item -Path "Env:$name" -Value $value
}
```

bash:

```bash
set -a
source .env
set +a
```

```bash
dotnet run --project src/Tasks.Api
dotnet run --project src/Tasks.Listener.Http
dotnet run --project src/Tasks.Listener.Consumer
```

## Scenario

1. `POST /api/v1/auth/login` as admin.
2. `POST /api/v1/admin/users`. Temporary password is in Mailpit.
3. Log in as that user and `POST /api/v1/auth/change-password`.
4. `PATCH /api/v1/admin/users/{id}` with `{ "canCreateProjects": true }`.
5. `POST /api/v1/projects`, then `GET /api/v1/projects/{id}/types` for the default `Task` type id.
6. `POST /api/v1/tasks` with header `Idempotency-Key`.
7. `POST /api/v1/tasks/{id}/comments`.
8. `GET /api/v1/events` on ports `5081` and `5082`.

PowerShell strips JSON quotes from `curl.exe`. Use `Invoke-RestMethod`.

## Tests

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```
