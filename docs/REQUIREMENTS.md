# Task Management Service — Requirements

This document is the source of truth for product, architecture, process, and code quality. All code, comments, API errors, logs, README, Docker, and tests are in English.

## 1. Goal

Build a Task Management Service on .NET 8 / ASP.NET Core with EF Core and PostgreSQL. The original assignment required create/delete/get of user tasks, a synchronous listener service, optional RabbitMQ/Kafka async flow, logging, README, and optional Docker, tests, XML docs, and OpenTelemetry. The agreed scope implements the mandatory assignment **and** the optional extras, plus the product decisions below.

## 2. Services and repository layout

Monorepo with three deployables:

- `Tasks.Api` — users, auth, projects, tasks, comments, avatars, event production
- `Tasks.Listener.Http` — synchronous HTTP event listener
- `Tasks.Listener.Consumer` — RabbitMQ consumer with the same event read API as the HTTP listener

Shared event contracts live only in `BuildingBlocks.Contracts`. Current `ContractVersion` is `1`.

Each service uses Clean Architecture projects: `Domain`, `Application`, `Infrastructure`, `Api`/`Worker`. EF Core exists only in Infrastructure. Each service has its own `DbContext`, migrations, database, tables, and area of responsibility.

One PostgreSQL instance, three databases:

- `tasks`
- `listener_http`
- `listener_consumer`

Listeners do not read each other's databases.

## 3. Users, auth, and mail

- No public registration.
- `SystemAdmin` is seeded at API startup from environment variables if missing.
- `SystemAdmin` creates users via `POST /api/v1/admin/users` with email and full name (`LastName`, `FirstName`, optional `MiddleName`).
- The system generates a temporary password: 12 characters, letters and digits, satisfying password rules.
- The password is emailed to the user. It is not returned in the API response and is not written to logs.
- If SMTP fails, the user is not created and the API returns `503`.
- `POST /api/v1/admin/users/{id}/resend-invite` generates a new temporary password, sets `MustChangePassword = true`, and sends mail. The old temporary password stops working.
- Mail text is English: login URL, email, temporary password, and the requirement to change the password on first login.
- Local/dev mail goes to Mailpit. Real SMTP is configurable via environment variables.
- Login is email + password.
- New accounts have `MustChangePassword = true`. After login, only `GET /api/v1/auth/me` and `POST /api/v1/auth/change-password` are allowed. Other endpoints return `403` with code `password_change_required`.
- Password rules: minimum 8 characters, at least one letter and one digit, must not equal email.
- Password hashing: ASP.NET Identity `PasswordHasher`.
- JWT access token, 15 minutes. Refresh token, 7 days, stored in the API database. Refresh rotates: old refresh is revoked and a new pair is issued. Logout revokes refresh.
- `GET /api/v1/auth/me` returns id, email, full name, `displayName`, `avatarUrl`, `mustChangePassword`, `canCreateProjects`, `isSystemAdmin`.
- Users cannot change FIO through the API. `SystemAdmin` can change email.
- `SystemAdmin` can deactivate a user. Deactivated users cannot log in; refresh tokens are revoked. No physical user delete.
- User search: `GET /api/v1/users?email=` and autocomplete `GET /api/v1/users/suggest?q=` by email, last name, first name, and middle name. Suggest requires at least 2 characters and returns at most 10 items: `id`, `email`, `displayName`, `avatarUrl`. Available to authenticated users who have already changed their password. Regular users do not get a full user dump.
- Admin APIs: `GET /api/v1/admin/users`, `PATCH /api/v1/admin/users/{id}` with `{ "canCreateProjects": true|false }`. `SystemAdmin` only.

## 4. Avatars

- Default avatar is a deterministic identicon derived from `userId`, GitLab-style. Default identicons are not stored as files.
- `PUT /api/v1/auth/me/avatar` uploads JPEG, PNG, or WebP, max 2 MB. No mandatory crop.
- `DELETE /api/v1/auth/me/avatar` restores the identicon.
- Users cannot change another user's avatar, except `SystemAdmin`.
- Storage is behind `IAvatarStorage` with `LocalAvatarStorage` and `S3AvatarStorage`.
- `AvatarStorage:Provider` is `Local` or `S3`. Default is `Local`.
- Local files live on API disk; Docker uses a volume. Database stores only the custom-avatar flag/path.
- S3 settings: `Endpoint`, `Bucket`, `AccessKey`, `SecretKey`, `ForcePathStyle=true` for MinIO. Bucket is created at startup if missing.
- Clients always read `GET /api/v1/users/{id}/avatar`. The API streams the file from Local or S3. Public bucket URLs are not exposed.
- `avatarUrl` is present on `me`, suggest, project members, and people on the task detail card: reporter, assignee, coauthors, watchers, comment authors.
- Compact task list items expose one `displayUser`: assignee if set, otherwise reporter, with `avatarUrl`.

## 5. Projects and permissions

- A project is required. A task cannot exist without a project.
- Only `SystemAdmin` or a user with `CanCreateProjects` can create a project. Others get `403`. The creator becomes `Owner`.
- Project name is required, 1..200 characters, unique case-insensitively among live projects.
- One owner per project. `Owner` can do everything `Admin` can, plus transfer ownership and delete the project. `Admin` manages members, types, and workflow, but does not delete the project.
- Project roles: `Owner`, `Admin`, `Member`, `Viewer`.
- Member APIs: `GET/POST /api/v1/projects/{id}/members`, `PATCH /api/v1/projects/{id}/members/{userId}` for role `Admin|Member|Viewer`, `DELETE` removes a member.
- `Member` sees all tasks in the project. `Viewer` sees a task only if they are reporter, assignee, coauthor, or watcher.
- Project list returns only projects where the user is a member, or all projects for `SystemAdmin`.
- Soft delete of a project by `Owner` hides the project and its tasks. Restore restores the project and tasks that were not deleted separately.
- Project APIs: `POST/GET/PUT /api/v1/projects`, types, statuses, transitions. No quantity-limit APIs.

## 6. Task types and workflow

- Each project has its own task types: `id`, `name`, `description`, `isActive`. Creating a project creates default type `Task`.
- A task always references a type from its project.
- Global default statuses: `New` (initial), `InProgress`, `Done` (final), with default transitions. Creating a type **copies** statuses and transitions into that type. Later global template changes do not rewrite live types.
- Statuses and transitions are relational, not JSON:
  - `TaskTypeStatuses` (`TaskTypeId`, `StatusId`, `Name`, `Order`, `IsInitial`, `IsFinal`)
  - `TaskTypeTransitions` (`TaskTypeId`, `FromStatusId`, `ToStatusId`) with a unique key on the triple
- Default transitions: `New ↔ InProgress ↔ Done`, and `Done → InProgress`.
- Only project `Admin`/`Owner` configure types, statuses, and transitions. Other members can read them.
- A type or status with live tasks cannot be deleted; a type can be deactivated. Transitions can be changed freely; existing task statuses stay as they are.
- No limits on number of types, tasks, or WIP.

## 7. Tasks and comments

Task fields: title, description, status, `CreatedAt`, `UpdatedAt`, project, type, reporter, optional assignee, coauthors, watchers. IDs are UUID. Timestamps are UTC and set by the server.

People on a task:

- `ReporterId` — creator, set to the current user
- `AssigneeId` — optional
- `CoAuthorIds`
- `WatcherIds`

Assignee, coauthors, and watchers must be members of the project.

Permissions:

- View: reporter, assignee, coauthors, watchers, project `Admin`/`Owner`, and project `Member` according to project visibility rules. `SystemAdmin` can view all.
- Edit fields: reporter, coauthors, assignee, project `Admin`/`Owner`
- Watcher is read-only
- Assign: reporter, coauthor, project `Admin`/`Owner`. A project member can take an unassigned task via `POST /api/v1/tasks/{id}/assignee/me`. Assignment does **not** change status.
- Soft delete and restore: reporter, project `Owner`, project `Admin`, `SystemAdmin` only

REST under `/api/v1`:

- `GET /api/v1/tasks` — permission-aware list with pagination `page` (1-based), `pageSize` default 20 max 100, filters `projectId`, `status`, `typeId`, `assigneeId`, `reporterId`, `search`, sort `createdAt|updatedAt|title|status|assignee`
- Optional `groupBy=status|assignee|type|project`. Without `groupBy`: `items/page/pageSize/totalCount`. With `groupBy`: `groups[]` with `key`, `totalCount`, and current page `items`
- Compact list item: id, title, status, dates, `displayUser`
- `GET /api/v1/tasks/{id}` — full card: project, type, status, reporter, assignee, coauthors, watchers, dates, allowed actions, allowed next statuses, last page of comments
- `POST /api/v1/tasks` — `projectId`, `typeId`, `title`, `description`, optional `assigneeId`, `coAuthorIds`, `watcherIds`. Initial status is the type's `IsInitial`. Header `Idempotency-Key` is required for idempotent create: same user + same key + same body returns the existing task. Key is unique per user and stored 24 hours.
- `PATCH /api/v1/tasks/{id}` — title, description, type, people. Status is not changed here.
- `PATCH /api/v1/tasks/{id}/status` — `{ "statusId": "..." }` only if the transition is allowed
- `DELETE /api/v1/tasks/{id}` — soft delete
- `POST /api/v1/tasks/{id}/restore`

Validation:

- `title` required, 1..200
- `description` max 4000
- comment 1..4000
- invalid body → `400` with field errors
- forbidden transition or conflict → `409`
- no permission → `403`
- missing entity or no right to see it → `404`

Comments:

- Fields: `id`, `taskId`, `authorId`, `body`, `createdAt`, `updatedAt`
- Anyone who can see the task can comment
- Author can edit/delete own comment; project `Admin`/`Owner` or `SystemAdmin` can delete others
- Soft delete
- `GET/POST /api/v1/tasks/{id}/comments`, `PATCH/DELETE /api/v1/tasks/{id}/comments/{commentId}`

## 8. Events and listeners

Event types: `TaskCreated`, `TaskUpdated`, `TaskStatusChanged`, `TaskAssigned`, `TaskDeleted`, `TaskRestored`, `CommentAdded`, `CommentUpdated`, `CommentDeleted`.

Each event has `EventId`, `OccurredAt`, `ActorUserId`, `ProjectId`, `TaskId`, `ContractVersion`, and payload.

Delivery is split:

- In the same DB transaction as the task change, write two independent outbox rows with the same `EventId`: `SyncOutbox` and `RabbitOutbox`
- `SyncOutbox` worker sends only HTTP to `Tasks.Listener.Http`
- `RabbitOutbox` worker publishes only to RabbitMQ
- No shared dispatcher that talks to both channels
- Failure of one channel does not block the other
- Delivery is at-least-once; each listener deduplicates by `EventId` in its own database
- Outbox retry: exponential backoff, max 10 attempts, then mark failed and log error
- HTTP listener calls use Polly Circuit Breaker: 5 consecutive failures, 30 second break. 5xx/timeouts are failures. 4xx is a contract error and is logged separately.
- If the listener is down, the task operation still succeeds for the client; outbox retries later
- Task API → HTTP listener uses a service JWT with audience `tasks-listener`. User bearer tokens are not accepted for event ingest.
- Both listeners persist events, log them through Serilog, and expose `GET /api/v1/events` with pagination and `GET /api/v1/events/{id}`
- Users read events with a user JWT and see only events of tasks they can access
- Functional behavior of sync and async listeners is the same

## 9. Observability

- Logs only through Serilog
- Sinks: Console and rolling File
- Enrichment: timestamp, level, machine, environment, application, correlation id, request id, user id, project id when present, trace id / span id
- Request logging and exception details
- Mask passwords, refresh tokens, and `Authorization`
- OpenTelemetry traces with console exporter. No Jaeger in v1.
- `/health` on API and listeners

## 10. Runtime and delivery

Docker Compose services:

- `postgres`
- `rabbitmq`
- `mailpit`
- `minio`
- `tasks-api`
- `listener-http`
- `listener-consumer`

README is short, English, step-by-step, and describes Compose and `dotnet run`.

Swagger UI is enabled in Development for each HTTP service.

XML documentation on public API, Application, and Domain types.

Tests:

- Unit tests for domain, permissions, and workflow
- Integration tests with Testcontainers for PostgreSQL, RabbitMQ, API, and both listeners: auth, CRUD, comments, idempotency, soft delete, and delivery to both listeners

## 11. Git and process

- Local path: `E:\Projects\TaskManagementService`
- Public GitHub repo: `Jmaxbe/TaskManagementService`
- Default branch: `main`
- First skeleton commit goes to `main`. After that, work happens on branches and PRs only. No direct push to `main`. No force push to `main`.
- Branch names: `feature/<kebab-case>`, `fix/<kebab-case>`, `chore/<kebab-case>`, `docs/<kebab-case>`, `test/<kebab-case>`
- Conventional Commits in English: `feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`. Subject ≤ 72 characters, no trailing period.
- One commit = one logical change. Do not mix unrelated work.
- Commit after a finished step, not after every file. Before commit: unit tests; if the step touches API, DB, or events, also integration tests. Red tests mean no commit.
- One PR per branch. Squash merge. One Conventional Commit on `main` per PR.
- No separate reviewer. Merge after green CI and no review findings.
- GitHub Actions on PR and push to `main`: restore, build, unit tests, integration tests.
- `main` requires PR and green checks.
- `.gitignore`: standard .NET plus logs, `.env`, local avatar files, Compose volume data, secrets.

## 12. Code quality

- SOLID is mandatory. Domain does not depend on infrastructure.
- DRY without premature abstractions.
- KISS: simplest design that meets these requirements.
- GoF only where it helps, e.g. storage strategy and Outbox.
- Methods have at most 2 parameters. `CancellationToken` does not count. More inputs go into one request/command/query object.
- Constructors may take all required DI dependencies.
- No service locator. Constructor DI only, with correct lifetimes.
- `DbContext`, repositories, and application services are `Scoped`. Thread-safe clients without request state are `Singleton`. Outbox workers create a scope per iteration.
- No hard line limits. Split a method when it contains several meaningful actions. A class must fulfill its role. Controllers contain no business logic.
- `Nullable` enable, implicit usings, root `.editorconfig`.
- `warnings as errors` in all projects, including tests.
- Public async methods accept `CancellationToken`.
- Magic values and configuration are extracted. URLs, connection strings, file limits, JWT lifetimes, avatar provider, SMTP, RabbitMQ come from configuration or env. Secrets are not committed.
- Empty `catch` is forbidden. Guard clauses at method start.
- Application uses plain services, no MediatR.
- Domain/application errors are custom exception types mapped to ProblemDetails `400/403/404/409`.
- Commands, queries, requests, and responses are `record`s. Domain entities are classes.
- Mapping is manual. No AutoMapper, Mapster, or Mapperly.
