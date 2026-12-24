# Task Management Service

.NET 8 task API with HTTP and RabbitMQ event listeners.

## Run

```powershell
Copy-Item .env.example .env
docker compose up --build
```

```bash
cp .env.example .env
docker compose up --build
```

## Open

- API: http://localhost:5080/swagger
- HTTP listener: http://localhost:5081/swagger
- RabbitMQ listener: http://localhost:5082/swagger
- Mailpit: http://localhost:8025
- Health: `/health` on ports `5080`, `5081`, `5082`

## Login

- Admin: `admin@example.local` / `Admin1234`
- Demo users, when `DemoSeed__Enabled=true`: `ivan.petrov@example.local`, `maria.sidorova@example.local`, `alexey.smirnov@example.local`, `olga.kuznetsova@example.local` / `Demo1234`

Stop: `docker compose down`

Local run, API scenario, and tests: [docs/RUNNING.md](docs/RUNNING.md)
