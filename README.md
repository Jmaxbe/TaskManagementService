# Task Management Service

Task Management Service on .NET 8. Full requirements: [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md).

This repository currently contains the solution foundation plus the auth, users, avatars, projects/workflow, and tasks/comments slice for `Tasks.Api`.

## Prerequisites

- .NET 8 SDK
- Docker Desktop (for local infrastructure and integration tests)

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

Copy values from [`.env.example`](.env.example) into the environment before `dotnet run`. Application containers are not part of this slice.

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

Integration tests only (requires Docker):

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

## Auth, admin, avatars, projects, and tasks

On startup `Tasks.Api` applies EF Core migrations to database `tasks` and seeds `SystemAdmin` when missing. Set these environment variables before local run (placeholders are in `.env.example`):

- `Jwt__SigningKey` — at least 32 characters; startup fails if it is missing or shorter
- `SystemAdmin__Email`, `SystemAdmin__Password`, `SystemAdmin__LastName`, `SystemAdmin__FirstName`

JWT lifetime defaults are 15 minutes for access tokens and 7 days for refresh tokens (`Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenDays`).

There is no public registration. `SystemAdmin` creates users with `POST /api/v1/admin/users`. The API emails a 12-character temporary password through SMTP (Mailpit on `localhost:1025` by default) and does not return the password. If SMTP fails, the user is not created and the API returns `503`. New users must call `POST /api/v1/auth/change-password` after login; other endpoints return `403` with code `password_change_required`.

Useful endpoints:

- `POST /api/v1/auth/login`, `POST /api/v1/auth/refresh`, `POST /api/v1/auth/logout`
- `GET /api/v1/auth/me`, `POST /api/v1/auth/change-password`
- `POST /api/v1/admin/users`, `GET /api/v1/admin/users`, `PATCH /api/v1/admin/users/{id}`, `POST /api/v1/admin/users/{id}/resend-invite`
- `GET /api/v1/users?email=`, `GET /api/v1/users/suggest?q=`
- `PUT /api/v1/auth/me/avatar`, `DELETE /api/v1/auth/me/avatar`
- `GET /api/v1/users/{id}/avatar`, `PUT /api/v1/users/{id}/avatar`, `DELETE /api/v1/users/{id}/avatar`

Avatars default to a generated identicon. Custom uploads accept JPEG, PNG, or WebP up to 2 MB. `AvatarStorage:Provider` is `Local` (default) or `S3`. Local files go to `data/avatars`. S3/MinIO uses `AvatarStorage:S3` and creates the bucket at startup if it is missing.

`SystemAdmin` or a user with `CanCreateProjects` can create a project with `POST /api/v1/projects`. The creator becomes `Owner`. Creating a project also creates the default type `Task` and copies the global workflow: statuses `New`, `InProgress`, `Done` and transitions `New ↔ InProgress ↔ Done` plus `Done → InProgress`. Project names are unique case-insensitively among live projects. `Owner` can soft-delete and restore a project.

Useful project endpoints:

- `POST/GET /api/v1/projects`, `GET/PUT/DELETE /api/v1/projects/{id}`, `POST /api/v1/projects/{id}/restore`
- `POST /api/v1/projects/{id}/owner` transfers ownership to an existing member; the previous owner becomes `Admin`
- `GET/POST /api/v1/projects/{id}/members`, `PATCH/DELETE /api/v1/projects/{id}/members/{userId}`
- `GET/POST /api/v1/projects/{id}/types`, `GET/PUT/DELETE /api/v1/projects/{id}/types/{typeId}`
- `GET/POST /api/v1/projects/{id}/types/{typeId}/statuses`, `PUT/DELETE .../statuses/{statusId}`
- `GET/PUT /api/v1/projects/{id}/types/{typeId}/transitions`

Tasks belong to a project and a type. `POST /api/v1/tasks` requires the `Idempotency-Key` header. The same user, key, and body replay the original task for 24 hours. New tasks start in the type's initial status. `PATCH /api/v1/tasks/{id}` updates fields and people; status changes go through `PATCH /api/v1/tasks/{id}/status` and return `409` when the transition is not allowed. Soft-deleted projects hide their tasks; restoring a project restores tasks that were not deleted separately.

`Member` sees every task in the project. `Viewer` sees a task only when they are reporter, assignee, coauthor, or watcher. Missing tasks and tasks the caller cannot see return `404`.

Useful task endpoints:

- `GET/POST /api/v1/tasks`, `GET/PATCH/DELETE /api/v1/tasks/{id}`
- `PATCH /api/v1/tasks/{id}/status`, `POST /api/v1/tasks/{id}/restore`, `POST /api/v1/tasks/{id}/assignee/me`
- `GET/POST /api/v1/tasks/{id}/comments`, `PATCH/DELETE /api/v1/tasks/{id}/comments/{commentId}`

Event delivery to the HTTP and RabbitMQ listeners is not implemented yet. Task changes currently invoke a no-op domain event hook that the events slice will replace with outbox writes.
